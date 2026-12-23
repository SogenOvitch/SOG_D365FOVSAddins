using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    // ===================================================================================
    // Component subclasses: each one owns its installation action. This is where your real
    // work goes - generating a class, writing a label, calling a service...
    // ===================================================================================

    /// <summary>Writes the label into its label file. Reports its own success message.</summary>
    public sealed class LabelComponent : InstallationComponent
    {
        private readonly D365Project project;
        private readonly D365LabelFile labelFile;
        private readonly string labelId;
        private readonly IEnumerable<LanguageEntry> languages;
        private readonly string labelDescription;
        private readonly bool insertLabels;

        public LabelComponent(D365Project project, D365LabelFile labelFile, string labelId, IEnumerable<LanguageEntry> languages, string labelDescription, bool insertLabels = false)
            : base("Label @" + labelFile.LabelFileId + ":" + labelId)
        {
            this.project = project;
            this.labelFile = labelFile;
            this.labelId = labelId;
            this.languages = languages;
            this.labelDescription = labelDescription;
            this.insertLabels = insertLabels;
        }

        public override async Task InstallAsync()
        {
            foreach (var language in languages.Where(language => !string.IsNullOrEmpty(language.LabelText)))
            {
                var currentLabelLanguage = labelFile.Languages.FirstOrDefault(labelLanguage => labelLanguage.Language == language.Language);

                currentLabelLanguage.Labels.Add(new D365Label(labelId, language.LabelText, labelDescription));
            }

            if (insertLabels == true)
            {
                labelFile.InsertLabelsIfNotExists(project);
            }

            MarkSuccess("Added to " + labelFile.LabelFileId + ".");
        }
    }
}
