using System.Collections;
using System.Collections.Generic;
using System.Linq;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class LabelDataSource : INameProjectLabelDataSource
    {
        public IList GetLabelFiles(object project)
        {
            var p = project as D365Project;
            if (p == null) return new List<D365LabelFile>();

            return p.ModelInfo.LabelFiles;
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
    }
}
