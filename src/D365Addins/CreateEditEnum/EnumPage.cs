using System.ComponentModel;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateEditEnum
{
    /// <summary>What is about the enum itself: whether it is extensible, and its label. Left out when extending one.</summary>
    [DesignerCategory("Code")]
    internal sealed class EnumPage : WizardPage
    {
        private readonly CheckBox extensibleBox;

        /// <param name="label">The label rows of the first page, which are placed here.</param>
        public EnumPage(LabelFieldSet label)
        {
            Padding = TemplateTheme.PagePadding;
            Caption = "Enum";
            Description = "Set the properties of the enum itself. Its values come next.";

            extensibleBox = new CheckBox { Text = string.Empty, AutoSize = true, UseVisualStyleBackColor = true, Checked = true };
            AddFieldRow("Extensible", false, extensibleBox);
            NudgeFieldTop(extensibleBox, 3);

            label.InsertInto(this, NextRow);
            label.AddLanguages();
        }

        [Browsable(false)]
        public bool IsExtensible => extensibleBox.Checked;

        /// <summary>For an enum to create: the user chooses, extensible by default, as in Visual Studio.</summary>
        public void OfferExtensible()
        {
            if (!extensibleBox.Enabled) extensibleBox.Checked = true;
            extensibleBox.Enabled = true;
            SetFieldHint(extensibleBox, "Other models can add values, and the system numbers them. Untick it to number the values yourself.");
        }

        /// <summary>For an enum that is there: changing it would renumber the values stored in the database.</summary>
        public void ShowExtensible(bool isExtensible)
        {
            extensibleBox.Checked = isExtensible;
            extensibleBox.Enabled = false;
            SetFieldHint(extensibleBox, "Not changed here: the values stored in the database depend on it.");
        }
    }
}
