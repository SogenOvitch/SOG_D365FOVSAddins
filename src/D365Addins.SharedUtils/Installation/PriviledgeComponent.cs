using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using D365Addins.SharedUtils;

using System.Collections.Generic;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class PriviledgeComponent : InstallationComponent
    {
        private readonly D365Project project;
        private readonly string priviledgeName;
        private readonly string menuItemName;
        private readonly EntryPointType menuItemType;
        private readonly AccessGrant grant;
        private readonly string label;

        public PriviledgeComponent(D365Project project, string priviledgeName, string menuItemName, EntryPointType menuItemType, AccessGrant grant, string label)
            : base("Priviledge " + priviledgeName)
        {
            this.project = project;
            this.priviledgeName = priviledgeName;
            this.menuItemName = menuItemName;
            this.menuItemType = menuItemType;
            this.grant = grant;
            this.label = label;
        }

        public override async Task InstallAsync()
        {
            var priviledge = MetaModelUtils.MetaModelService.GetSecurityPrivilege(menuItemName);

            if (priviledge == null)
            {
                priviledge = new AxSecurityPrivilege()
                {
                    Name = priviledgeName,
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

                MetaModelUtils.MetaModelService.CreateSecurityPrivilege(priviledge, modelSaveInfo);
            }

            project.VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
            {
                new MetadataReference(priviledge.Name, priviledge.GetType())
            });
        }
    }
}
