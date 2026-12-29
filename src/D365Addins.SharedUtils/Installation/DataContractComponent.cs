using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using System.Collections.Generic;
using System.Linq;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class DataContractComponent : XppClassComponent
    {
        private readonly IEnumerable<DataContractProperty> properties;

        public DataContractComponent(D365Project project, string className, IEnumerable<DataContractProperty> properties)
            : base(project, "Data contract class", className)
        {
            this.properties = properties;
        }

        protected override XppClass CreateXppClass()
        {
            return DataContracts.FromMembers(className, properties.Select(property =>
                new XppMember(property.Type, property.Name)
                {
                    DataMemberKey = XppNaming.ToPascalCase(property.Name),
                    Attributes = AttributesOf(property).ToArray()
                }
            ));
        }

        private static IEnumerable<XppAttribute> AttributesOf(DataContractProperty property)
        {
            // Without the attribute, the dialog shows the label of the type.
            if (!property.LabelIsFromType && !string.IsNullOrWhiteSpace(property.LabelId))
            {
                yield return XppAttributes.SysOperationLabel(property.LabelId.Trim());
            }
            yield return XppAttributes.SysOperationControlVisibility(property.Visible);
        }
    }
}
