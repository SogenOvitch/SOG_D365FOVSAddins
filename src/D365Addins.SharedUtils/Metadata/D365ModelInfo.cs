using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;

namespace D365Addins.SharedUtils
{
    public class D365ModelInfo
    {
        public string Name => AxModelInfo.Name;
        public ModelInfo AxModelInfo { get; set; }

        public bool HasLabels => LabelFiles.Count > 0;
        public List<D365LabelFile> LabelFiles { get; set; } = new List<D365LabelFile>();
    }
}
