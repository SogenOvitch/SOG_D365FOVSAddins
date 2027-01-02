using System.Collections.Generic;
using System.Linq;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>Where the labels of the rows of a grid are looked up, and where the new ones go (<see cref="RowLabel"/>).</summary>
    public sealed class RowLabelSource
    {
        private readonly LabelDataSource labels;
        private D365Project project;

        public RowLabelSource(LabelSearchEngine labels)
        {
            this.labels = new LabelDataSource(labels);
        }

        /// <summary>The file the new labels go in.</summary>
        public D365LabelFile LabelFile { get; private set; }

        /// <summary>The languages of the file.</summary>
        public IReadOnlyList<string> Languages { get; private set; } = new string[0];

        public void Use(D365Project newProject, D365LabelFile labelFile)
        {
            project = newProject;
            LabelFile = labelFile;
            Languages = labelFile?.Languages.Select(x => x.Language).ToList() ?? new List<string>();
        }

        /// <summary>The label of an ID of the file, or of a full reference; null when there is none.</summary>
        public ExistingLabel Find(string labelId)
        {
            return string.IsNullOrWhiteSpace(labelId) ? null : labels.FindLabel(project, LabelFile, labelId);
        }

        /// <summary>The label to create, with its texts.</summary>
        internal LabelComponent Component(string labelId, IEnumerable<LanguageEntry> texts, string description)
        {
            return new LabelComponent(project, LabelFile, labelId, texts, description);
        }
    }
}
