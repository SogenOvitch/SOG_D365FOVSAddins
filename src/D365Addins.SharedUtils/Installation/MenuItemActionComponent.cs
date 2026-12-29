using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public sealed class MenuItemActionComponent : MenuItemComponent<AxMenuItemAction>
    {
        public MenuItemActionComponent(D365Project project, string menuItemName, MenuItemObjectType menuItemObjectType, string menuItemObjectName, string label)
            : base(project, "Action menu item", menuItemName, menuItemObjectType, menuItemObjectName, label)
        {
        }

        protected override void Save(AxMenuItemAction menuItem, ModelSaveInfo saveInfo)
        {
            if (Exists) MetaModelUtils.MetaModelService.UpdateMenuItemAction(menuItem, saveInfo);
            else MetaModelUtils.MetaModelService.CreateMenuItemAction(menuItem, saveInfo);
        }
    }
}
