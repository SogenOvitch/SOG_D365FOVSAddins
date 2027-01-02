using D365KnowledgeBase.XppTemplate;

using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateContractsFromJson
{
    /// <summary>The JSON to read, and whether it is a body or a schema.</summary>
    [DesignerCategory("Code")]
    internal sealed class JsonPage : WizardPage
    {
        private readonly ComboBox sourceBox;
        private readonly TextBox jsonBox;

        public JsonPage()
        {
            Caption = "JSON";
            Description = "Paste an example of the data, or the JSON schema that describes it.";
            Padding = TemplateTheme.PagePadding;

            sourceBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            sourceBox.Items.Add("JSON body (an example of the data)"); // in the order of JsonContractSource
            sourceBox.Items.Add("JSON schema");
            sourceBox.SelectedIndex = 0;
            AddFieldRow("Content", false, sourceBox);
            SetFieldHint(sourceBox, "A body gives the types from its values. A schema gives them exactly.");

            WizardScale scale = WizardScale.For(this);
            AddRow(TemplateTheme.CreateListHeader("JSON",
                "One data contract is generated per object. Comments and trailing commas are accepted.", null, scale));

            jsonBox = new TextBox
            {
                Multiline = true,
                AcceptsReturn = true,
                AcceptsTab = true,
                WordWrap = false,
                MaxLength = 0,
                ScrollBars = ScrollBars.Both,
                Dock = DockStyle.Fill,
                Font = new Font("Consolas", Font.Size),
            };
            // Room at the right for the error mark.
            scale.SetMargin(jsonBox, new Padding(0, 0, FieldMargin.Right, 0));
            AddRow(jsonBox, SizeType.Percent, 100f);
        }

        /// <summary>The classes of the JSON, read when the user goes on. Another object each time the JSON has changed.</summary>
        [Browsable(false)]
        public JsonContracts Contracts { get; private set; }

        private JsonContractSource Source => (JsonContractSource)sourceBox.SelectedIndex;

        private string readText;
        private JsonContractSource readSource;

        protected override Control ValidateFields()
        {
            // The same JSON keeps its classes, and the names given to them.
            if (Contracts != null && readText == jsonBox.Text && readSource == Source) return null;

            try
            {
                Contracts = JsonContracts.Read(jsonBox.Text, Source);
                readText = jsonBox.Text;
                readSource = Source;
                return null;
            }
            catch (FormatException ex)
            {
                Contracts = null;
                MarkInvalid(jsonBox, ex.Message);
                return jsonBox;
            }
        }
    }
}
