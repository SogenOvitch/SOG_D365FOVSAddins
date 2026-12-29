using D365KnowledgeBase.Labels;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    public class D365LabelFile
    {
        public string LabelFileId => Languages.First().LabelFileId;
        public List<D365LabelLanguage> Languages { get; set; } = new List<D365LabelLanguage>();

        /// <summary>How metadata and code refer to a label of the file: <c>@MyLabels:MyReport</c>.</summary>
        public string Reference(string labelId)
        {
            return "@" + LabelFileId + ":" + labelId;
        }

        /// <summary>The ID of the label a full reference names, or null when it is one of another file.</summary>
        public string IdOf(string reference)
        {
            return LabelReference.TryParse(reference, out string file, out string labelId)
                && string.Equals(file, LabelFileId, StringComparison.OrdinalIgnoreCase) ? labelId : null;
        }

        /// <summary>Whether the label is in the file, in any language.</summary>
        public bool Contains(string labelId)
        {
            return Languages.Any(x => x.Find(labelId) != null);
        }

        public void InsertLabelsIfNotExists(D365Project project = null)
        {
            Languages.ForEach(x => x.InsertLabelsIfNotExists(project));
        }
    }
}
