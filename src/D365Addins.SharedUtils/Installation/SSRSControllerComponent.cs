using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

namespace D365Addins.SharedUtils
{
    public sealed class SSRSControllerComponent : XppClassComponent
    {
        private readonly string reportName;
        private readonly string label;

        public SSRSControllerComponent(D365Project project, string className, string reportName, string label)
            : base(project, "Controller class", className)
        {
            this.reportName = reportName;
            this.label = label;
        }

        protected override XppClass CreateXppClass()
        {
            return Controllers.Ssrs(className, label, reportName);
        }
    }
}
