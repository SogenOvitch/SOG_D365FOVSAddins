using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.Collections;
using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// A class, a table or a form that methods are added to: what it has, unsaved changes included, and what can go
    /// into it.
    /// </summary>
    public sealed class MethodOwner
    {
        private readonly IMethodCollection element;
        /// <summary>Null when the code of the declaration cannot be read.</summary>
        private readonly XppClassHeader header;

        private MethodOwner(XppElementKind kind, INamedObject element, string declaration)
        {
            Kind = kind;
            Name = element.Name;
            this.element = (IMethodCollection)element;
            header = XppClassHeader.TryParse(declaration);
        }

        public XppElementKind Kind { get; }

        /// <summary>Its name, as it is written in the metadata.</summary>
        public string Name { get; }

        /// <summary>The element of that name, or null when there is none.</summary>
        public static MethodOwner Of(XppElementKind kind, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;

            switch (kind)
            {
                case XppElementKind.Class:
                    var axClass = DesignerFile.ReadAsOpen<AxClass>(name);
                    return axClass == null ? null : new MethodOwner(kind, axClass, axClass.Declaration);
                case XppElementKind.Table:
                    var table = DesignerFile.ReadAsOpen<AxTable>(name);
                    return table == null ? null : new MethodOwner(kind, table, table.Declaration);
                case XppElementKind.Form:
                    var form = DesignerFile.ReadAsOpen<AxForm>(name);
                    return form == null ? null : new MethodOwner(kind, form, form.Methods.FirstOrDefault(x => Is(x.Name, "classDeclaration"))?.Source);
                default:
                    throw new NotSupportedException("No methods are added to a " + kind + ".");
            }
        }

        /// <summary>The metadata type of a kind of element.</summary>
        public static Type MetadataTypeOf(XppElementKind kind)
        {
            switch (kind)
            {
                case XppElementKind.Class: return typeof(AxClass);
                case XppElementKind.Table: return typeof(AxTable);
                case XppElementKind.Form: return typeof(AxForm);
                default: throw new NotSupportedException("No methods are added to a " + kind + ".");
            }
        }

        /// <summary>Why no method can be added to it from a project of that model, or null.</summary>
        public string ProblemIn(ModelInfo model)
        {
            if (header?.IsInterface == true) return Name + " is an interface: its methods have no code.";

            var models = MetadataSearch.ModelsOf(Name, MetadataTypeOf(Kind));
            if (models.Any(x => Is(x.Name, model.Name))) return null;

            return Name + (models.Count == 0 ? " is part of the system" : " is in model " + string.Join(", ", models.Select(x => x.DisplayName))) +
                ", not in the project's. Add the methods to an extension class of your model instead.";
        }

        public bool Has(string methodName)
        {
            return Enumerable.Range(0, element.MethodCount()).Any(i => Is(element.GetMethod(i).Name, methodName));
        }

        /// <summary>Whether it can have variables of its own, and so parm methods: a table has none.</summary>
        public bool DeclaresVariables => Kind != XppElementKind.Table;

        /// <summary>Whether it is a data contract: its parm methods then have an attribute.</summary>
        public bool IsDataContract => header?.Attribute("DataContract") != null;

        /// <summary>The templates of the catalog that go into it. An extension or abstract class has no instance to create.</summary>
        public IReadOnlyList<MethodTemplate> Templates =>
            header?.Attribute("ExtensionOf") != null || header?.Has("abstract") == true
                ? new MethodTemplate[0]
                : MethodTemplates.For(Kind);

        /// <summary>For a table, the keys to find a record with, the best first; none for another element.</summary>
        public IReadOnlyList<TableKey> Keys => element is AxTable table ? TableKey.Of(table) : new TableKey[0];

        /// <summary>What writes the methods into it, with the variables they need.</summary>
        public Artifact Component(D365Project project, string artifactType, IReadOnlyList<XppMethod> methods, IReadOnlyList<XppField> variables = null)
        {
            switch (Kind)
            {
                case XppElementKind.Class: return new MethodComponent<AxClass>(project, artifactType, Name, methods, variables);
                case XppElementKind.Table: return new MethodComponent<AxTable>(project, artifactType, Name, methods, variables);
                default: return new MethodComponent<AxForm>(project, artifactType, Name, methods, variables);
            }
        }

        private static bool Is(string name, string expected)
        {
            return string.Equals(name, expected, StringComparison.OrdinalIgnoreCase);
        }
    }
}
