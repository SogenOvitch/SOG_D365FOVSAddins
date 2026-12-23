using D365Addins.SharedUtils;

using D365KnowledgeBase.XppTemplate;

using System.Threading.Tasks;

namespace D365Addins.SharedUtils
{
    public sealed class SSRSControllerComponent : XppClassComponent
    {
        private readonly string reportName;
        private readonly string label;

        public SSRSControllerComponent(D365Project project, string className, string reportName, string label)
            : base(project, className, "Controller class " + className)
        {
            this.reportName = reportName;
            this.label = label;
        }

        public override async Task InstallAsync()
        {
            XppClass = Controllers.Ssrs(className, label, reportName);

            await base.InstallAsync();
        }
    }
}
