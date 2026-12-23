using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus;

// Core has one too.
using IRootElement = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.IRootElement;

using System;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Where a menu item element goes for a clicked node: into it when it is the menu, the menu extension or a submenu,
    /// otherwise right after it in its container.
    /// </summary>
    public sealed class MenuElementPlacement
    {
        /// <summary>The designer's id for a menu item element, as its New commands know it.</summary>
        public static readonly Guid MenuItemElementClassId =
            Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus.MenuElementMenuItem.DomainClassId;

        private MenuElementPlacement(IElementDefinition container, IElementDefinition after)
        {
            Container = container;
            After = after;
        }

        /// <summary>The menu, the menu extension, or a submenu.</summary>
        public IElementDefinition Container { get; }

        /// <summary>The element the new one follows, or null to put it last in <see cref="Container"/>.</summary>
        public IElementDefinition After { get; }

        public static MenuElementPlacement For(MenuDesignerContext target)
        {
            var node = target.Node;

            if (node is IRootElement || node is IMenuElementSubMenu)
            {
                return new MenuElementPlacement(node, null);
            }

            var container = MenuDesignerTree.ContainerOf(node, target.Root);
            if (container == null)
            {
                throw new InvalidOperationException("The menu or submenu holding " + MenuDesignerTree.NameOf(node) +
                    " was not found in the designer of " + target.RootName + ".");
            }
            return new MenuElementPlacement(container, node);
        }

        /// <summary>Whether the element's context menu has New > Menu Item.</summary>
        public static bool CanAdd(object element)
        {
            return DesignerCommands.CanAdd(element, MenuItemElementClassId);
        }

        public static string NameOf(IElementDefinition element)
        {
            return element is IRootElement ? "the menu" : MenuDesignerTree.NameOf(element);
        }
    }
}
