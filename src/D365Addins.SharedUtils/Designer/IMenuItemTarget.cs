using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Where a wizard can put a reference to the menu item it creates: a form control (a Menu Function Button) or a
    /// menu node (a menu item element).
    /// </summary>
    public interface IMenuItemTarget : IDesignerTarget
    {
        /// <summary>The step that adds the reference, to run after the one creating the menu item.</summary>
        InstallationComponent CreateComponent(D365Project project, string menuItemName,
                                              MenuItemType menuItemType);
    }
}
