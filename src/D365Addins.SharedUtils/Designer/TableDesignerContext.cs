using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;

using System;
using System.Collections.Generic;
using System.Linq;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The table node a designer add-in was started on (the table, the table extension, their Fields node or one of
    /// their fields), with the document of that designer: the table, or the table extension. A wizard can add a field
    /// there for the EDT it creates.
    /// </summary>
    /// <remarks>
    /// Known by name, not by its automation root: the Fields node is the parent's <c>BaseFields</c> collection, which
    /// knows neither its parent nor its root (<c>CollectionElement</c> has no model element of its own).
    /// </remarks>
    public sealed class TableDesignerContext : DesignerContext, ITableFieldTarget
    {
        public TableDesignerContext(IElementDefinition node, IElementDefinition fieldsNode, string rootName, bool isExtension,
                                    string baseTableName, IEnumerable<ModelInfo> rootModels)
            : base(rootName, isExtension ? typeof(AxTableExtension) : typeof(AxTable), baseTableName, rootModels)
        {
            Node = node ?? throw new ArgumentNullException(nameof(node));
            FieldsNode = fieldsNode ?? throw new ArgumentNullException(nameof(fieldsNode));
            IsExtension = isExtension;
        }

        /// <summary>The node that was clicked: the root itself, its Fields node, or a field.</summary>
        public IElementDefinition Node { get; }

        public override bool IsExtension { get; }

        /// <summary>
        /// The designer's Fields node, which holds the New > String, Integer... commands. Its items are the document's
        /// own fields: in an extension, not those of the table.
        /// </summary>
        public IElementDefinition FieldsNode { get; }

        /// <summary>The document's own fields, as the designer holds them, saved or not.</summary>
        public IEnumerable<IBaseField> Fields => FieldsNode.VisualChildren.OfType<IBaseField>();

        public override string Caption => "Add field ?";

        public override string DisplayText => RootName;

        public override string CannotAddReason(ModelInfo model)
        {
            return TableFieldComponent.CannotAddReason(this, model);
        }

        public InstallationComponent CreateComponent(D365Project project, string edtName)
        {
            return new TableFieldComponent(project, this, edtName);
        }

        /// <summary>The Fields node of a table or table extension designer's root.</summary>
        public static IElementDefinition FieldsOf(IRootElement root)
        {
            return (IElementDefinition)(root as ITable)?.BaseFields ?? (root as ITableExtension)?.BaseFields;
        }
    }
}
