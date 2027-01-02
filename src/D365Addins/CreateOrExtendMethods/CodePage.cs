using D365Addins.SharedUtils;

using System.ComponentModel;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateOrExtendMethods
{
    /// <summary>The code that will be written, to read before it is.</summary>
    [DesignerCategory("Code")]
    internal sealed class CodePage : WizardPage
    {
        private readonly TextBox codeBox = CodeBox.Create();
        private string problem;

        public CodePage()
        {
            Caption = "Code";
            Padding = TemplateTheme.PagePadding;
            AddRow(codeBox, SizeType.Percent, 100f);
        }

        /// <param name="nothingToWrite">What is missing when there is nothing to write; null otherwise.</param>
        public void Show(string description, string code, string nothingToWrite)
        {
            Description = nothingToWrite ?? description;
            codeBox.Text = code;
            problem = nothingToWrite;
        }

        protected override Control ValidateFields()
        {
            if (problem == null) return base.ValidateFields();

            MarkInvalid(codeBox, problem);
            return codeBox;
        }
    }
}
