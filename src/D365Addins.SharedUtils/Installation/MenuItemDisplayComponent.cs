using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using D365Addins.SharedUtils;

using System.Collections.Generic;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class MenuItemDisplayComponent : InstallationComponent
    {
        private readonly D365Project project;
        private readonly string menuItemName;
        private readonly MenuItemObjectType menuItemObjectType;
        private readonly string menuItemObjectName;
        private readonly string label;

        public MenuItemDisplayComponent(D365Project project, string menuItemName, MenuItemObjectType menuItemObjectType, string menuItemObjectName, string label)
            : base("MenuItemDisplay " + menuItemName)
        {
            this.project = project;
            this.menuItemName = menuItemName;
            this.menuItemObjectType = menuItemObjectType;
            this.menuItemObjectName = menuItemObjectName;
            this.label = label;
        }

        public override async Task InstallAsync()
        {
            var menuItem = MetaModelUtils.MetaModelService.GetMenuItemDisplay(menuItemName);

            if (menuItem == null)
            {
                menuItem = new AxMenuItemDisplay()
                {
                    Name = menuItemName,
                    ObjectType = menuItemObjectType,
                    Object = menuItemObjectName,
                    SubscriberAccessLevel = new AccessGrant()
                    {
                        Read = AccessGrantPermission.Allow,
                    },
                    Label = label,
                };
                var modelSaveInfo = new ModelSaveInfo(project.ModelInfo.AxModelInfo);

                MetaModelUtils.MetaModelService.CreateMenuItemDisplay(menuItem, modelSaveInfo);
            }

            project.VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
            {
                new MetadataReference(menuItem.Name, menuItem.GetType())
            });
        }
    }
}
