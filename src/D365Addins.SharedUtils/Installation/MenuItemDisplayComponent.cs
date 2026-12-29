using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public sealed class MenuItemDisplayComponent : MenuItemComponent<AxMenuItemDisplay>
    {
        public MenuItemDisplayComponent(D365Project project, string menuItemName, MenuItemObjectType menuItemObjectType, string menuItemObjectName, string label)
            : base(project, "Display menu item", menuItemName, menuItemObjectType, menuItemObjectName, label)
        {
        }

        protected override void Save(AxMenuItemDisplay menuItem, ModelSaveInfo saveInfo)
        {
            if (Exists) MetaModelUtils.MetaModelService.UpdateMenuItemDisplay(menuItem, saveInfo);
            else MetaModelUtils.MetaModelService.CreateMenuItemDisplay(menuItem, saveInfo);
        }
    }
}
