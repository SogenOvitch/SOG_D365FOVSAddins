using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;

using System;

using Classes = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Classes;
using DataEntityViews = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.DataEntityViews;
using IRootElement = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.IRootElement;
using Maps = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Maps;
using Tables = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;
using Views = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Views;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// What an extension class can extend, from the node a designer add-in was started on: a class, a table, a view, a map, a
    /// data entity, a form, or a data source, a data source field or a control of a form. In the designer of an extension, the
    /// element extended.
    /// </summary>
    public static class DesignerTarget
    {
        /// <summary>What a node stands for; for a method, or the node of the methods, what has them.</summary>
        /// <exception cref="InvalidOperationException">No class can extend it. The message is for the user.</exception>
        public static ExtensionTarget Of(IElementDefinition node)
        {
            switch (node)
            {
                case IMethodBase method:
                    return OfMethod(method);
                case IFormControl control:
                    return OfControl(control, control.RootElement);
                case IFormDataSourceRoot dataSource:
                    return OfDataSource(dataSource, dataSource.RootElement);
                case IFormDataSourceField field:
                    return OfDataField(field, field.RootElement);
                case Classes.IClassItem _:
                case Classes.IClassItemHasMethods _:
                    return Of(node as IRootElement, XppElementKind.Class);
                case Tables.ITable _:
                case Tables.ITableExtension _:
                case Tables.ITableHasMethods _:
                    return Of(node as IRootElement, XppElementKind.Table);
                case Views.IView _:
                case Views.IViewExtension _:
                case Views.IViewHasMethods _:
                    return Of(node as IRootElement, XppElementKind.View);
                case Maps.IMap _:
                case Maps.IMapHasMethods _:
                    return Of(node as IRootElement, XppElementKind.Map);
                case DataEntityViews.IDataEntityView _:
                case DataEntityViews.IDataEntityViewExtension _:
                case DataEntityViews.IDataEntityViewHasMethods _:
                    return Of(node as IRootElement, XppElementKind.DataEntity);
                case IForm _:
                case IFormExtension _:
                case IFormHasMethods _:
                    return Of(node as IRootElement, XppElementKind.Form);
                default:
                    throw new InvalidOperationException("No extension class can be written for this element: " +
                        "only for classes, tables, views, maps, data entities and forms.");
            }
        }

        private static ExtensionTarget OfMethod(IMethodBase node)
        {
            var root = node.RootElement;
            switch (node)
            {
                case Classes.IMethod method:
                    return Of(root ?? method.ClassItem, XppElementKind.Class);
                case Tables.IMethod method:
                    return Of(root ?? method.Table, XppElementKind.Table);
                case Views.IMethod method:
                    return Of(root ?? method.View, XppElementKind.View);
                case Maps.IMethod method:
                    return Of(root ?? method.Map, XppElementKind.Map);
                case DataEntityViews.IMethod method:
                    return Of(root ?? method.DataEntity, XppElementKind.DataEntity);
                case IFormMethod method:
                    return Of(root ?? method.Form, XppElementKind.Form);
                case IFormDataSourceRootMethod method:
                    return OfDataSource(method.FormDataSourceRoot, root);
                case IFormDataSourceFieldMethod method:
                    return OfDataField(method.FormDataSourceField, root);
                case IFormControlMethod method:
                    return OfControl(method.FormControl, root);
                default:
                    throw new InvalidOperationException("The methods of this element cannot be extended with Chain of Command: " +
                        "only those of classes, tables, views, maps, data entities and forms can.");
            }
        }

        private static ExtensionTarget Of(IRootElement root, XppElementKind kind)
        {
            return ExtensionTarget.Of(kind, NameOf(root, kind));
        }

        private static ExtensionTarget OfDataSource(IFormDataSourceRoot dataSource, IRootElement root)
        {
            return ExtensionTarget.OfDataSource(NameOf(root ?? dataSource.Form, XppElementKind.FormDataSource), dataSource.Name);
        }

        private static ExtensionTarget OfDataField(IFormDataSourceField field, IRootElement root)
        {
            return ExtensionTarget.OfDataField(NameOf(root ?? (field.FormDataSource as IFormDataSourceRoot)?.Form, XppElementKind.FormDataField),
                field.FormDataSource.Name, field.DataField);
        }

        private static ExtensionTarget OfControl(IFormControl control, IRootElement root)
        {
            return ExtensionTarget.OfControl(NameOf(root ?? control.FormDesign?.Form, XppElementKind.FormControl), control.Name);
        }

        /// <summary>
        /// The name of the element, or of the one its extension extends. The node of the methods knows no element: it is the one
        /// of its designer, the active window.
        /// </summary>
        private static string NameOf(IRootElement root, XppElementKind kind)
        {
            return root != null
                ? ExtensionUtils.BaseNameOf(root.Name)
                : DesignerDocuments.ActiveDesignerOrCodeName(MethodOwner.MetadataTypeOf(kind))
                    ?? throw new InvalidOperationException("The element was not found: start from the element itself.");
        }
    }
}
