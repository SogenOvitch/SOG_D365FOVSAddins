using D365KnowledgeBase.Labels;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class LabelDataSource : INameProjectLabelDataSource, IExistingLabelSource
    {
        private readonly LabelSearchEngine labels;

        /// <param name="labels">Finds the labels of the other files, those given by their full reference.</param>
        public LabelDataSource(LabelSearchEngine labels)
        {
            this.labels = labels ?? throw new ArgumentNullException(nameof(labels));
        }

        public IList GetLabelFiles(object project)
        {
            return (project as D365Project)?.LabelFilesOwnFirst() ?? new List<D365LabelFile>();
        }

        public string GetLabelDescription(object project)
        {
            var p = project as D365Project;
            return p == null ? string.Empty : p.VSProjectNode.Name;
        }

        public IEnumerable<LanguageEntry> GetLanguages(object project, object labelFile)
        {
            var file = labelFile as D365LabelFile;
            if (file == null) return new List<LanguageEntry>();

            return file.Languages.Select(language => new LanguageEntry(language.Language, string.Empty));
        }

        public ExistingLabel FindLabel(object project, object labelFile, string labelId)
        {
            var file = labelFile as D365LabelFile;
            if (LabelReference.IsReference(labelId))
            {
                string ownId = file?.IdOf(labelId);
                if (ownId == null) return FindReference(labelId, file);
                labelId = ownId;
            }

            // Read from the disk as it is now: the wizard may just have written it.
            var found = file?.Languages
                .Select(language => new { language.Language, Label = language.Find(labelId) })
                .Where(x => x.Label != null)
                .ToList();
            if (found == null || found.Count == 0) return null;

            string description = found.Select(x => x.Label.Description).FirstOrDefault(x => !string.IsNullOrEmpty(x));
            return new ExistingLabel(description, found.Select(x => new LanguageEntry(x.Language, x.Label.Text)));
        }

        /// <summary>A label of any file, in en-US and in the languages of the file chosen, if there is one.</summary>
        private ExistingLabel FindReference(string reference, D365LabelFile file)
        {
            var texts = new[] { LabelLanguages.Base }
                .Concat(file?.Languages.Select(language => language.Language) ?? Enumerable.Empty<string>())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(language => new { Language = language, Text = labels.TextOf(reference, language) })
                .Where(x => x.Text != null) // null: no such label in that language
                .ToList();

            return texts.Count == 0 ? null : new ExistingLabel(null, texts.Select(x => new LanguageEntry(x.Language, x.Text)));
        }

        /// <summary>Why a project has no label file to choose, for <see cref="NameProjectLabelPage.NoLabelFileMessage"/>.</summary>
        public static string NoLabelFileMessage(object project)
        {
            return "Model " + (project as D365Project)?.ModelInfo.Name +
                " has no label file: add one to it, or select a project of another model.";
        }
    }
}
