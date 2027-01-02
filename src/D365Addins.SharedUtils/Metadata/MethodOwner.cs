using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.Collections;
using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// An element, or a data source, a field or a control of a form, that methods are added to: in the element itself, or in an
    /// extension class of it. What it has, unsaved changes included, and what can go into it.
    /// </summary>
    public sealed class MethodOwner
    {
        private const string ClassDeclaration = "classDeclaration";

        private readonly IReadOnlyList<AxMethod> code;
        private readonly SystemMethods systemMethods;
        /// <summary>The elements it inherits methods from, the closest first.</summary>
        private readonly IEnumerable<Base> bases;
        /// <summary>Of a class or a form; null for another element, or when its code cannot be read.</summary>
        private readonly XppClassHeader header;
        private readonly AxTable table;
        private IReadOnlyList<ExtendableMethod> methods;

        private MethodOwner(ExtensionTarget target, IEnumerable<AxMethod> code, SystemMethods systemMethods,
                            string declaration = null, IEnumerable<Base> bases = null, AxTable table = null)
        {
            Target = target;
            Model = ModelOf(target.RootName, MetadataTypeOf(target.Kind));
            this.code = code.Where(x => !Is(x.Name, ClassDeclaration)).ToList();
            this.systemMethods = systemMethods;
            this.bases = bases ?? new Base[0];
            this.table = table;
            header = XppClassHeader.TryParse(declaration);
        }

        /// <summary>What it is, for an extension class: its names are written as in the metadata.</summary>
        public ExtensionTarget Target { get; }

        public XppElementKind Kind => Target.Kind;

        /// <summary>The model of the element, or of the form; null for one of the system.</summary>
        public ModelInfo Model { get; }

        /// <summary>The element, or the part of a form; null when there is none.</summary>
        public static MethodOwner Of(ExtensionTarget target)
        {
            switch (target.Kind)
            {
                case XppElementKind.Class:
                    var axClass = DesignerFile.ReadAsOpen<AxClass>(target.RootName);
                    return axClass == null ? null : new MethodOwner(ExtensionTarget.Of(target.Kind, axClass.Name), axClass.Methods, null,
                        axClass.Declaration, BasesOfClass(XppClassHeader.TryParse(axClass.Declaration)?.Extends ?? axClass.Extends));
                case XppElementKind.Table:
                    var axTable = DesignerFile.ReadAsOpen<AxTable>(target.RootName);
                    return axTable == null ? null : new MethodOwner(ExtensionTarget.Of(target.Kind, axTable.Name), axTable.Methods,
                        SystemMethods.OnRecord(), bases: BasesOfTable(axTable.Extends), table: axTable);
                case XppElementKind.View:
                    return OfRecord<AxView>(target);
                case XppElementKind.Map:
                    return OfRecord<AxMap>(target);
                case XppElementKind.DataEntity:
                    return OfRecord<AxDataEntityView>(target);
                default:
                    var form = DesignerFile.ReadAsOpen<AxForm>(target.RootName);
                    return form == null ? null : OfForm(form, target);
            }
        }

        private static MethodOwner OfRecord<T>(ExtensionTarget target) where T : class, INamedObject, IMethodCollection
        {
            var element = DesignerFile.ReadAsOpen<T>(target.RootName);
            return element == null ? null : new MethodOwner(ExtensionTarget.Of(target.Kind, element.Name),
                Enumerable.Range(0, element.MethodCount()).Select(element.GetMethod), SystemMethods.OnRecord());
        }

        private static MethodOwner OfForm(AxForm form, ExtensionTarget target)
        {
            switch (target.Kind)
            {
                case XppElementKind.Form:
                    return new MethodOwner(ExtensionTarget.Of(target.Kind, form.Name), form.Methods, SystemMethods.OnForm(),
                        form.Methods.FirstOrDefault(x => Is(x.Name, ClassDeclaration))?.Source);
                case XppElementKind.FormDataSource:
                    var dataSource = form.DataSources.FirstOrDefault(x => Is(x.Name, target.PartName));
                    return dataSource == null ? null : new MethodOwner(ExtensionTarget.OfDataSource(form.Name, dataSource.Name),
                        dataSource.Methods, SystemMethods.OnDataSource());
                case XppElementKind.FormDataField:
                    foreach (var owner in FormParts.DataSources(form))
                    {
                        var field = owner.Fields.FirstOrDefault(x => Is(owner.Name + "." + x.DataField, target.PartName));
                        if (field != null) return new MethodOwner(ExtensionTarget.OfDataField(form.Name, owner.Name, field.DataField),
                            field.Methods, SystemMethods.OnDataField());
                    }
                    return null;
                default:
                    var control = form.Design.FindControlByName(target.PartName);
                    return control == null ? null : new MethodOwner(ExtensionTarget.OfControl(form.Name, control.Name), control.Methods,
                        SystemMethods.OnControl(control));
            }
        }

        /// <summary>The metadata type of a kind of element; for a part of a form, that of the form.</summary>
        public static Type MetadataTypeOf(XppElementKind kind)
        {
            switch (kind)
            {
                case XppElementKind.Class: return typeof(AxClass);
                case XppElementKind.Table: return typeof(AxTable);
                case XppElementKind.View: return typeof(AxView);
                case XppElementKind.Map: return typeof(AxMap);
                case XppElementKind.DataEntity: return typeof(AxDataEntityView);
                default: return typeof(AxForm);
            }
        }

        // ================= What can be done =================

        /// <summary>Whether it is in a model, and not in another one only: methods can then be written into it.</summary>
        public bool IsIn(ModelInfo model)
        {
            return MetadataSearch.ModelsOf(Target.RootName, MetadataTypeOf(Kind)).Any(x => Is(x.Name, model.Name));
        }

        /// <summary>Why no method can be written into it, or null.</summary>
        public string Problem => header?.IsInterface == true ? Target.Name + " is an interface: its methods have no code." : null;

        /// <summary>Why a class of a given model cannot extend it, or null: its package has to see the element.</summary>
        public string ExtensionProblemIn(ModelInfo model)
        {
            if (header?.IsInterface == true)
                return Target.Name + " is an interface: its methods have no code to wrap. Extend the classes that implement it.";
            if (header?.Attribute("ExtensionOf") != null)
                return Target.Name + " is an extension class itself: start from what it extends.";
            if (header?.Has("internal") == true && !(Model != null && Is(Model.Module, model.Module)))
                return Target.Name + " is internal: only its own package can extend it.";

            return ExtensionUtils.MissingReference(model, Model, Target.DisplayText);
        }

        // ================= Its methods =================

        /// <summary>Whether it has code for a method of that name.</summary>
        public bool Has(string methodName)
        {
            return code.Any(x => Is(x.Name, methodName));
        }

        /// <summary>
        /// The methods to extend or to override, by name: those it has code for, those it inherits, and those of the system. Of
        /// the last two, only the ones that can be.
        /// </summary>
        public IReadOnlyList<ExtendableMethod> Methods => methods ?? (methods = ReadMethods());

        private IReadOnlyList<ExtendableMethod> ReadMethods()
        {
            var found = new Dictionary<string, ExtendableMethod>(StringComparer.OrdinalIgnoreCase);
            void Add(AxMethod method, ModelInfo model, bool isOwn, bool isSystemMethod, string origin)
            {
                if (found.ContainsKey(method.Name)) return;

                var methodHeader = TryRead(method);
                if (methodHeader == null || !isOwn && !isSystemMethod && IsClosed(methodHeader)) return;
                found.Add(method.Name, new ExtendableMethod(methodHeader, Kind, model, isOwn, isSystemMethod, origin));
            }

            foreach (var method in code)
            {
                bool isSystemMethod = IsSystemMethod(method);
                Add(method, Model, true, isSystemMethod, isSystemMethod ? "System, overridden" : "Own method");
            }
            foreach (var element in bases)
            {
                foreach (var method in element.Methods) Add(method, element.Model, false, false, "Inherited from " + element.Name);
            }
            foreach (var method in systemMethods?.Overridable ?? new AxMethod[0]) Add(method, null, false, true, "System method");

            return found.Values.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        /// A method with a call to <c>super</c> overrides one. The system tells nothing of some, as those of the controls written
        /// in X++.
        /// </summary>
        private bool IsSystemMethod(AxMethod method)
        {
            return systemMethods != null && (systemMethods.Has(method.Name) ||
                ExtensionTarget.IsFormPart(Kind) && Regex.IsMatch(method.Source, @"\bsuper\s*\(", RegexOptions.IgnoreCase));
        }

        /// <summary>Whether a method of the base class is for that class alone.</summary>
        private static bool IsClosed(XppMethodHeader method)
        {
            return new[] { "static", "private", "final", "delegate" }.Any(method.Has) || Is(method.Name, "new") || Is(method.Name, "finalize");
        }

        private static XppMethodHeader TryRead(AxMethod method)
        {
            try
            {
                return SystemMethods.HeaderOf(method);
            }
            catch (FormatException)
            {
                // Code that is being written.
                return null;
            }
        }

        // ================= New methods =================

        /// <summary>
        /// Whether it can have variables, and so parm methods. A part of a form has none of its own: only its extension class can.
        /// </summary>
        /// <param name="inExtension">Whether they are for an extension class of it.</param>
        public static bool DeclaresVariables(XppElementKind kind, bool inExtension)
        {
            return kind == XppElementKind.Class || kind == XppElementKind.Form || inExtension && ExtensionTarget.IsFormPart(kind);
        }

        /// <summary>Whether it is a data contract: its parm methods then have an attribute.</summary>
        public bool IsDataContract => header?.Attribute("DataContract") != null;

        /// <summary>The templates of the catalog that go into it. An extension or abstract class has no instance to create.</summary>
        /// <param name="inExtension">Whether they are for an extension class of it.</param>
        public IReadOnlyList<MethodTemplate> Templates(bool inExtension)
        {
            bool hasNoInstance = header?.Attribute("ExtensionOf") != null || header?.Has("abstract") == true;
            return MethodTemplates.For(Kind).Where(x => !hasNoInstance && (x.GoesInExtension || !inExtension)).ToList();
        }

        /// <summary>For a table, the keys to find a record with, the best first; none for another element.</summary>
        public IReadOnlyList<TableKey> Keys => table == null ? new TableKey[0] : TableKey.Of(table);

        /// <summary>What writes the methods into the element itself, or into the part of the form, with the variables they need.</summary>
        public Artifact Component(D365Project project, string artifactType, IReadOnlyList<XppMethod> methods, IReadOnlyList<XppField> variables = null)
        {
            string name = Target.RootName;
            switch (Kind)
            {
                case XppElementKind.Class: return new MethodComponent<AxClass>(project, artifactType, name, methods, variables);
                case XppElementKind.Table: return new MethodComponent<AxTable>(project, artifactType, name, methods, variables);
                case XppElementKind.View: return new MethodComponent<AxView>(project, artifactType, name, methods, variables);
                case XppElementKind.Map: return new MethodComponent<AxMap>(project, artifactType, name, methods, variables);
                case XppElementKind.DataEntity: return new MethodComponent<AxDataEntityView>(project, artifactType, name, methods, variables);
                default:
                    return new MethodComponent<AxForm>(project, artifactType, name, methods, variables,
                        part: ExtensionTarget.IsFormPart(Kind) ? Target : null);
            }
        }

        // ================= What it inherits from =================

        private static IEnumerable<Base> BasesOfClass(string className)
        {
            return SystemMethods.WithBases(className).TakeWhile(x => !Is(x.Name, "Object"))
                .Select(x => new Base(x.Name, ModelOf(x.Name, typeof(AxClass)), x.Methods));
        }

        private static IEnumerable<Base> BasesOfTable(string tableName)
        {
            var met = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (!string.IsNullOrEmpty(tableName) && met.Add(tableName))
            {
                var element = MetadataSearch.Read<AxTable>(tableName);
                if (element == null) yield break;

                yield return new Base(element.Name, ModelOf(element.Name, typeof(AxTable)), element.Methods);
                tableName = element.Extends;
            }
        }

        private static ModelInfo ModelOf(string name, Type metadataType)
        {
            return MetadataSearch.ModelsOf(name, metadataType).FirstOrDefault();
        }

        private static bool Is(string name, string expected)
        {
            return string.Equals(name, expected, StringComparison.OrdinalIgnoreCase);
        }

        private sealed class Base
        {
            public Base(string name, ModelInfo model, IEnumerable<AxMethod> methods)
            {
                Name = name;
                Model = model;
                Methods = methods;
            }

            public string Name { get; }

            public ModelInfo Model { get; }

            public IEnumerable<AxMethod> Methods { get; }
        }
    }
}
