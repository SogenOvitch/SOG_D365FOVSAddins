using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Writes a label into its label file, in each language it has a text for. One that exists is used as it is: only
    /// a language it is missing from gets the text.
    /// </summary>
    public sealed class LabelComponent : Artifact
    {
        private readonly D365Project project;
        private readonly D365LabelFile labelFile;
        private readonly string labelId;
        private readonly List<LanguageEntry> texts;
        private readonly string labelDescription;

        public LabelComponent(D365Project project, D365LabelFile labelFile, string labelId, IEnumerable<LanguageEntry> languages, string labelDescription)
            : base("Label", labelFile.Reference(labelId))
        {
            this.project = project;
            this.labelFile = labelFile;
            this.labelId = labelId;
            this.labelDescription = labelDescription;
            texts = languages.Where(language => !string.IsNullOrEmpty(language.LabelText)).ToList();
            ExistingRule = ExistingArtifactRule.Reuse;
        }

        /// <summary>True when nothing is left to write.</summary>
        public override bool CheckExists()
        {
            return texts.Count == 0
                ? labelFile.Contains(labelId)
                : texts.All(text => LanguageOf(text)?.Find(labelId) != null);
        }

        public override Task GenerateAsync()
        {
            foreach (var text in texts)
            {
                var language = LanguageOf(text) ?? throw new InvalidOperationException(
                    "Label file " + labelFile.LabelFileId + " has no language " + text.Language + ".");

                language.Labels.RemoveAll(label => label.LabelId == labelId); // left by a try that failed
                language.Labels.Add(new D365Label(labelId, text.LabelText, labelDescription));
            }

            labelFile.InsertLabelsIfNotExists(project);
            return Task.CompletedTask;
        }

        private D365LabelLanguage LanguageOf(LanguageEntry text)
        {
            return labelFile.Languages.FirstOrDefault(language => language.Language == text.Language);
        }
    }
}
