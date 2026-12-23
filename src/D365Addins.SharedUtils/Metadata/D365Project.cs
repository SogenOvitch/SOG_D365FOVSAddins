using Microsoft.Dynamics.Framework.Tools.ProjectSystem;

namespace D365Addins.SharedUtils
{
    public class D365Project
    {
        public string Name => OAVSProject.Name;
        public OAVSProject OAVSProject { get; set; }
        public VSProjectNode VSProjectNode { get; set; }
        public D365ModelInfo ModelInfo { get; set; }
    }
}
