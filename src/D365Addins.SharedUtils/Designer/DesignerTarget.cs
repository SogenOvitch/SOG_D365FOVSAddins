using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.Collections;
using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;

using System;
using System.Collections.Generic;
using System.Linq;

using Classes = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Classes;
using DataEntityViews = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.DataEntityViews;
using IRootElement = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.IRootElement;
using Maps = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Maps;
using Tables = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;
using Views = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Views;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// What an extension class can extend, from the node a designer add-in was started on: a class, a table, a view, a map,
    /// a data entity, a form, or a data source, a data source field or a control of a form.
    /// </summary>
    public sealed class DesignerTarget
    {
        private bool isInternal;

        private DesignerTarget(ExtensionTarget target, Type rootType, IEnumerable<AxMethod> methods, Func<AxMethod, bool> isSystemMethod = null)
        {
            Target = target;
            Model = MetadataSearch.ModelsOf(target.RootName, rootType).FirstOrDefault();
            Methods = methods;
            IsSystemMethod = isSystemMethod ?? (x => true);
        }

        public ExtensionTarget Target { get; }

        /// <summary>The model of the element, or of the form.</summary>
        public ModelInfo Model { get; }

        /// <summary>The methods it has code for.</summary>
        internal IEnumerable<AxMethod> Methods { get; }

        /// <summary>Whether a method overrides one of the system. Only told for a part of a form.</summary>
        internal Func<AxMethod, bool> IsSystemMethod { get; }

        /// <summary>What a designer node stands for. The root node of an extension stands for the element it extends.</summary>
        /// <exception cref="InvalidOperationException">No class can extend it, or it cannot be read. The message is for the user.</exception>
        public static DesignerTarget Of(IElementDefinition node)
        {
            switch (node)
            {
                case IFormControl control:
                    return OfControl(control, null);
                case IFormDataSourceRoot dataSource:
                    return OfDataSource(dataSource, null);
                case IFormDataSourceField field:
                    return OfDataField(field, null);
                case Classes.IClassItem root:
                    return OfClass(root);
                case Tables.ITable _:
                case Tables.ITableExtension _:
                    return Of<AxTable>((IRootElement)node, XppElementKind.Table);
                case Views.IView _:
                case Views.IViewExtension _:
                    return Of<AxView>((IRootElement)node, XppElementKind.View);
                case Maps.IMap root:
                    return Of<AxMap>(root, XppElementKind.Map);
                case DataEntityViews.IDataEntityView _:
                case DataEntityViews.IDataEntityViewExtension _:
                    return Of<AxDataEntityView>((IRootElement)node, XppElementKind.DataEntity);
                case IForm _:
                case IFormExtension _:
                    return Of<AxForm>((IRootElement)node, XppElementKind.Form);
                default:
                    throw new InvalidOperationException("No extension class can be written for this element: " +
                        "only for classes, tables, views, maps, data entities and forms.");
            }
        }

        /// <summary>Why a class of a given model cannot extend it, or null: its package has to see the element.</summary>
        public string ProblemIn(ModelInfo model)
        {
            return (isInternal && !IsInPackageOf(model) ? Target.RootName + " is internal: only its own package can extend it." : null)
                ?? ExtensionUtils.MissingReference(model, Model, Target.DisplayText);
        }

        internal bool IsInPackageOf(ModelInfo model)
        {
            return Model != null && string.Equals(Model.Module, model.Module, StringComparison.OrdinalIgnoreCase);
        }

        // ================= By element =================
        // The root is that of the designer the node is in.

        internal static DesignerTarget OfClass(IRootElement root)
        {
            var axClass = ReadRoot<AxClass>(root);

            // Read from the code: the files hold no property for it.
            var header = XppClassHeader.TryParse(axClass.Declaration);

            if (header?.IsInterface == true)
                throw new InvalidOperationException(axClass.Name + " is an interface: its methods have no code to wrap. Extend the classes that implement it.");
            if (header?.Attribute("ExtensionOf") != null)
                throw new InvalidOperationException(axClass.Name + " is an extension class itself: start from what it extends.");

            return new DesignerTarget(ExtensionTarget.Of(XppElementKind.Class, axClass.Name), typeof(AxClass), axClass.Methods)
            {
                isInternal = header?.Has("internal") == true,
            };
        }

        internal static DesignerTarget Of<T>(IRootElement root, XppElementKind kind)
            where T : class, INamedObject, IMethodCollection
        {
            var element = ReadRoot<T>(root);
            return new DesignerTarget(ExtensionTarget.Of(kind, element.Name), typeof(T),
                Enumerable.Range(0, element.MethodCount()).Select(element.GetMethod));
        }

        internal static DesignerTarget OfDataSource(IFormDataSourceRoot dataSource, IRootElement root)
        {
            var form = ReadRoot<AxForm>(root ?? dataSource.RootElement ?? dataSource.Form);
            var axDataSource = form.DataSources.FirstOrDefault(x => IsNamed(x.Name, dataSource.Name))
                ?? throw NotOnForm("Data source " + dataSource.Name, form);

            return new DesignerTarget(ExtensionTarget.OfDataSource(form.Name, axDataSource.Name), typeof(AxForm), axDataSource.Methods,
                FormSystemMethods.IsOverrideOnDataSource);
        }

        internal static DesignerTarget OfDataField(IFormDataSourceField field, IRootElement root)
        {
            var form = ReadRoot<AxForm>(root ?? field.RootElement ?? (field.FormDataSource as IFormDataSourceRoot)?.Form);
            string dataSourceName = field.FormDataSource.Name;
            var axField = DataSourcesOf(form).Where(x => IsNamed(x.Name, dataSourceName))
                .SelectMany(x => x.Fields).FirstOrDefault(x => IsNamed(x.DataField, field.DataField))
                ?? throw NotOnForm("Field " + field.DataField + " of data source " + dataSourceName, form);

            return new DesignerTarget(ExtensionTarget.OfDataField(form.Name, dataSourceName, axField.DataField), typeof(AxForm), axField.Methods,
                FormSystemMethods.IsOverrideOnDataField);
        }

        internal static DesignerTarget OfControl(IFormControl control, IRootElement root)
        {
            var form = ReadRoot<AxForm>(root ?? control.RootElement ?? control.FormDesign?.Form);
            var axControl = form.Design.FindControlByName(control.Name)
                ?? throw NotOnForm("Control " + control.Name, form);

            return new DesignerTarget(ExtensionTarget.OfControl(form.Name, axControl.Name), typeof(AxForm), axControl.Methods,
                x => FormSystemMethods.IsOverrideOnControl(axControl, x));
        }

        // ================= Reading =================

        /// <summary>
        /// The element of the designer, with what it has unsaved. In the designer of an extension, the element extended,
        /// whose methods it shows.
        /// </summary>
        private static T ReadRoot<T>(IRootElement root) where T : class, INamedObject
        {
            string name = root == null ? null : ExtensionUtils.BaseNameOf(root.Name);

            return root?.GetMetadataType() as T
                ?? MetadataSearch.Read<T>(name)
                ?? throw new InvalidOperationException("The element was not found" + (name == null ? "." : ": " + name + "."));
        }

        /// <summary>The data sources of a form, with those they refer to and derive, at any depth.</summary>
        private static IEnumerable<AxFormDataSource> DataSourcesOf(AxForm form)
        {
            return form.DataSources.SelectMany(x => WithInner(x));
        }

        private static IEnumerable<AxFormDataSource> WithInner(AxFormDataSource dataSource)
        {
            var inner = dataSource.ReferencedDataSources.Cast<AxFormDataSource>();
            if (dataSource is AxFormDataSourceRoot root) inner = inner.Concat(root.DerivedDataSources);

            return new[] { dataSource }.Concat(inner.SelectMany(WithInner));
        }

        private static bool IsNamed(string name, string expected)
        {
            return string.Equals(name, expected, StringComparison.OrdinalIgnoreCase);
        }

        private static InvalidOperationException NotOnForm(string part, AxForm form)
        {
            return new InvalidOperationException(part + " is not in form " + form.Name + " itself: what an extension adds cannot be extended.");
        }
    }
}
