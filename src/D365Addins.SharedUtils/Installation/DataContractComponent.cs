using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class DataContractComponent : XppClassComponent
    {
        private readonly IEnumerable<DataContractProperty> properties;

        public DataContractComponent(D365Project project, string className, IEnumerable<DataContractProperty> properties)
            : base(project, className, "DataContract class " + className)
        {
            this.properties = properties;
        }

        public override async Task InstallAsync()
        {
            XppClass = DataContracts.FromMembers(className, properties.Select(property =>
                new XppMember(property.Type, property.Name)
                {
                    DataMemberKey = XppNaming.ToPascalCase(property.Name),
                    Attributes = new XppAttribute[] { XppAttributes.SysOperationControlVisibility(property.Visible) }
                }
            ));

            await base.InstallAsync();
        }
    }
}
