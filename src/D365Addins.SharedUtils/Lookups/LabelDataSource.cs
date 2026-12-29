using System.Collections;
using System.Collections.Generic;
using System.Linq;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class LabelDataSource : INameProjectLabelDataSource, IExistingLabelSource
    {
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
            var found = (labelFile as D365LabelFile)?.Languages
                .Select(language => new { language.Language, Label = language.Find(labelId) })
                .Where(x => x.Label != null)
                .ToList();
            if (found == null || found.Count == 0) return null;

            string description = found.Select(x => x.Label.Description).FirstOrDefault(x => !string.IsNullOrEmpty(x));
            return new ExistingLabel(description, found.Select(x => new LanguageEntry(x.Language, x.Label.Text)));
        }

        /// <summary>Why a project has no label file to choose, for <see cref="NameProjectLabelPage.NoLabelFileMessage"/>.</summary>
        public static string NoLabelFileMessage(object project)
        {
            return "Model " + (project as D365Project)?.ModelInfo.Name +
                " has no label file: add one to it, or select a project of another model.";
        }
    }
}
