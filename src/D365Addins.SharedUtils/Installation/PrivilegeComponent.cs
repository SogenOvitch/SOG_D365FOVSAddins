using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using D365Addins.SharedUtils;

using System.Collections.Generic;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class PrivilegeComponent : InstallationComponent
    {
        private readonly D365Project project;
        private readonly string privilegeName;
        private readonly string menuItemName;
        private readonly EntryPointType menuItemType;
        private readonly AccessGrant grant;
        private readonly string label;

        public PrivilegeComponent(D365Project project, string privilegeName, string menuItemName, EntryPointType menuItemType, AccessGrant grant, string label)
            : base("Privilege " + privilegeName)
        {
            this.project = project;
            this.privilegeName = privilegeName;
            this.menuItemName = menuItemName;
            this.menuItemType = menuItemType;
            this.grant = grant;
            this.label = label;
        }

        public override async Task InstallAsync()
        {
            var privilege = MetaModelUtils.MetaModelService.GetSecurityPrivilege(privilegeName);

            if (privilege == null)
            {
                privilege = new AxSecurityPrivilege()
                {
                    Name = privilegeName,
                    EntryPoints = new Microsoft.Dynamics.AX.Metadata.Core.Collections.KeyedObjectCollection<AxSecurityEntryPointReference>
                    {
                        new AxSecurityEntryPointReference()
                        {
                            Name = menuItemName,
                            ObjectType = menuItemType,
                            ObjectName = menuItemName,
                            Grant = grant,
                        }
                    },
                    Label = label,
                };
                var modelSaveInfo = new ModelSaveInfo(project.ModelInfo.AxModelInfo);

                MetaModelUtils.MetaModelService.CreateSecurityPrivilege(privilege, modelSaveInfo);
            }

            project.VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
            {
                new MetadataReference(privilege.Name, privilege.GetType())
            });
        }
    }
}
