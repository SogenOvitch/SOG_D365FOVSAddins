using D365KnowledgeBase.XppTemplate;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class DataProviderComponent : XppClassComponent
    {
        private readonly string contractClass;
        private readonly IEnumerable<DataProviderProperty> properties;

        public DataProviderComponent(D365Project project, string className, string contractClass, IEnumerable<DataProviderProperty> properties)
            : base(project, className, "DataProvider class " + className)
        {
            this.contractClass = contractClass;
            this.properties = properties;
        }

        public override async Task InstallAsync()
        {
            XppClass = DataProviders.Ssrs(className, contractClass, properties.Select(property =>
                new XppMember(property.Type, property.Name)
            ), true);

            await base.InstallAsync();
        }
    }
}
