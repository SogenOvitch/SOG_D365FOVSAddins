using D365Addins.SharedUtils;

using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateMethods
{
    /// <summary>The properties of the class or the form: a variable with its parm method for each.</summary>
    [DesignerCategory("Code")]
    internal sealed class ParmMethodsPage : ListPage<ParmMethodsPage.PropertyRow>
    {
        private readonly CheckBox defaultParameterBox;
        private readonly CheckBox contractBox;
        private MethodOwner owner;

        public ParmMethodsPage()
            : base("Properties", "Each one becomes a variable with its parm method. A variable that is declared already is used as it is.")
        {
            Caption = "Parm methods";

            AddColumn(new DataGridViewTextBoxColumn
            {
                Name = nameof(PropertyRow.Name),
                HeaderText = "Name",
                DataPropertyName = nameof(PropertyRow.Name),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            }, isMain: true);
            TypeColumn = new DataGridViewTextBoxColumn
            {
                Name = nameof(PropertyRow.Type),
                HeaderText = "Type",
                DataPropertyName = nameof(PropertyRow.Type),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            };
            AddColumn(TypeColumn);

            // The last one first: each goes to the top, with its hint.
            contractBox = CheckBox();
            InsertFieldRow(0, "Data contract", false, contractBox);
            NudgeFieldTop(contractBox, 3);
            SetFieldHint(contractBox, "Puts the attribute DataMember on the methods.");

            defaultParameterBox = CheckBox();
            InsertFieldRow(0, "Default value", false, defaultParameterBox);
            NudgeFieldTop(defaultParameterBox, 3);
            SetFieldHint(defaultParameterBox, "Callers can read the property without a parameter: parmName(Name _name = name).");
        }

        public DataGridViewColumn TypeColumn { get; }

        /// <summary>The properties entered.</summary>
        [Browsable(false)]
        public IEnumerable<XppMember> Members => Items.Select(x => new XppMember(x.Type, XppNaming.ToCamelCase(x.Name))
        {
            DataMemberKey = XppNaming.ToPascalCase(x.Name),
        });

        /// <summary>How the methods are written.</summary>
        [Browsable(false)]
        public ParmMethodOptions Options => new ParmMethodOptions
        {
            DefaultParameter = defaultParameterBox.Checked,
            ContractAttributes = contractBox.Checked,
        };

        /// <param name="isOnlyPage">Whether no other method is to be added: a property is then needed.</param>
        public void Show(MethodOwner element, bool isOnlyPage)
        {
            Description = isOnlyPage
                ? "Enter the properties to add to " + element.Name + "."
                : "Enter the properties to add to " + element.Name + ", or go on without any.";
            RequireAtLeastOneRow = isOnlyPage;

            if (owner == null || owner.Kind != element.Kind || owner.Name != element.Name)
            {
                contractBox.Checked = element.IsDataContract;
                SetFieldRowVisible(contractBox, element.IsDataContract);
            }
            owner = element;
        }

        protected override PropertyRow CreateItem()
        {
            return new PropertyRow();
        }

        protected override string ValidateItem(PropertyRow row)
        {
            if (row.Name.Length == 0) return "Name is required.";
            if (!XppNaming.IsIdentifier(row.Name)) return "\"" + row.Name + "\" is not a valid name.";
            if (XppNaming.IsKeyword(row.Name)) return "\"" + row.Name + "\" is a keyword of X++: no variable can have this name.";
            if (Items.Any(x => x != row && string.Equals(x.Name, row.Name, StringComparison.OrdinalIgnoreCase)))
                return "\"" + row.Name + "\" is there twice.";

            string methodName = new XppMember(row.Type, row.Name).ParmMethodName;
            if (owner.Has(methodName)) return owner.Name + " has a method " + methodName + " already.";

            if (row.Type.Length == 0) return "Type is required.";
            if (!MetaModelUtils.IsDataType(row.Type) && !MetadataSearch.Exists(row.Type, typeof(AxClass), typeof(AxTable)))
                return "Type \"" + row.Type + "\" is not a base type, an extended data type, a base enum, a class or a table.";

            return contractBox.Checked && string.Equals(row.Type, "List", StringComparison.OrdinalIgnoreCase)
                ? "A List in a data contract needs the type of its items, in the attribute DataCollection: write this one by hand."
                : null;
        }

        private static CheckBox CheckBox()
        {
            return new CheckBox { Text = string.Empty, AutoSize = true, UseVisualStyleBackColor = true, Checked = true };
        }

        internal sealed class PropertyRow : ObservableModel
        {
            private string name = string.Empty;
            private string type = string.Empty;

            public string Name
            {
                get { return name; }
                set { SetField(ref name, (value ?? string.Empty).Trim()); }
            }

            public string Type
            {
                get { return type; }
                set { SetField(ref type, (value ?? string.Empty).Trim()); }
            }
        }
    }
}
