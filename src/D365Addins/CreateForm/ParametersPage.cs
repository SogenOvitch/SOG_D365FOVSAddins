using D365Addins.SharedUtils;

using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateForm
{
    /// <summary>What a parameters form has besides its table: the tabs to start with.</summary>
    [DesignerCategory("Code")]
    internal sealed class ParametersPage : WizardPage
    {
        private const string ModuleEnum = "NumberSeqModule";

        private readonly CheckBox generalBox;
        private readonly CheckBox numberSequencesBox;
        private readonly ComboBox moduleBox;

        public ParametersPage()
        {
            Padding = TemplateTheme.PagePadding;
            Caption = "Parameters form";
            Description = "Choose the tabs of the form. Without any, it is empty and only creates the record of the table when it opens.";

            generalBox = CheckBox("General tab",
                "An empty tab for the fields of the table. Add them to the table, then to this tab.");
            numberSequencesBox = CheckBox("Number sequences tab",
                "The list where users choose the number sequence of each data type of your module. It stays empty until " +
                "your model has a class that extends NumberSeqApplicationModule for the module.");

            moduleBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems,
            };
            AddFieldRow("Module", true, moduleBox);
            SetFieldHint(moduleBox, "The value of the enum " + ModuleEnum + " for your module. To have your own, add it first with an extension of this enum.");

            numberSequencesBox.CheckedChanged += (s, e) => SetFieldRowVisible(moduleBox, numberSequencesBox.Checked);
            SetFieldRowVisible(moduleBox, false);
        }

        /// <summary>The project of the form, for what its model has to reference.</summary>
        [Browsable(false)]
        public Func<D365Project> Project { get; set; }

        [Browsable(false)]
        public bool GeneralTab => generalBox.Checked;

        /// <summary>The value of NumberSeqModule whose number sequences the form lists; null for no such tab.</summary>
        [Browsable(false)]
        public string NumberSequenceModule => numberSequencesBox.Checked ? ModuleOf(moduleBox.Text) : null;

        /// <summary>Reads the modules, again when coming back: the user may have added one meanwhile.</summary>
        protected override void OnEnter(WizardPageChangingEventArgs e)
        {
            base.OnEnter(e);

            string typed = moduleBox.Text;
            moduleBox.Items.Clear();
            moduleBox.Items.AddRange(EnumTarget.Of(ModuleEnum, Project()).Values
                .Select(x => x.Value.Name).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray<object>());
            moduleBox.Text = typed;
        }

        protected override Control ValidateFields()
        {
            Control invalid = base.ValidateFields();
            if (!numberSequencesBox.Checked) return invalid;

            string problem = ParametersFormComponent.NumberSequencesProblemIn(Project().ModelInfo.AxModelInfo);
            if (problem != null) return invalid ?? Invalid(numberSequencesBox, problem);
            if (NumberSequenceModule == null)
            {
                return invalid ?? Invalid(moduleBox, moduleBox.Text.Trim().Length == 0
                    ? "Module is required."
                    : ModuleEnum + " has no value " + moduleBox.Text.Trim() + ".");
            }
            return invalid;
        }

        private Control Invalid(Control field, string message)
        {
            MarkInvalid(field, message);
            return field;
        }

        private string ModuleOf(string typed)
        {
            return moduleBox.Items.Cast<string>().FirstOrDefault(x => string.Equals(x, typed.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private CheckBox CheckBox(string caption, string hint)
        {
            var box = new CheckBox { Text = string.Empty, AutoSize = true, UseVisualStyleBackColor = true };
            AddFieldRow(caption, false, box);
            NudgeFieldTop(box, 3);
            SetFieldHint(box, hint);
            return box;
        }
    }
}
