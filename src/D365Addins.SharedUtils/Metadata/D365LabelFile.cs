using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    public class D365LabelFile
    {
        public string LabelFileId => Languages.First().LabelFileId;
        public List<D365LabelLanguage> Languages { get; set; } = new List<D365LabelLanguage>();

        public void InsertLabelsIfNotExists(D365Project project = null)
        {
            Languages.ForEach(x => x.InsertLabelsIfNotExists(project));
        }
    }
}
