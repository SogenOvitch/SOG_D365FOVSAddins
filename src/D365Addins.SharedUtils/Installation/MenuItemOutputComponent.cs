using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public sealed class MenuItemOutputComponent : MenuItemComponent<AxMenuItemOutput>
    {
        public MenuItemOutputComponent(D365Project project, string menuItemName, MenuItemObjectType menuItemObjectType, string menuItemObjectName, string label)
            : base(project, "Output menu item", menuItemName, menuItemObjectType, menuItemObjectName, label)
        {
        }

        protected override void Save(AxMenuItemOutput menuItem, ModelSaveInfo saveInfo)
        {
            if (Exists) MetaModelUtils.MetaModelService.UpdateMenuItemOutput(menuItem, saveInfo);
            else MetaModelUtils.MetaModelService.CreateMenuItemOutput(menuItem, saveInfo);
        }
    }
}
