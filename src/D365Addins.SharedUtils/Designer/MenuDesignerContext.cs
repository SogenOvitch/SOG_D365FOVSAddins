using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus;

using System;
using System.Collections.Generic;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The menu node a designer add-in was started on (the menu, the menu extension, or one of their elements), with the
    /// document of that designer: the menu, or the menu extension. A wizard can put a menu item element there for the
    /// menu item it creates.
    /// </summary>
    public sealed class MenuDesignerContext : DesignerContext, IMenuItemTarget
    {
        public MenuDesignerContext(IElementDefinition node, IRootElement root, string baseMenuName,
                                   IEnumerable<ModelInfo> rootModels)
            : base(root?.Name, root is IMenuExtension ? typeof(AxMenuExtension) : typeof(AxMenu), baseMenuName, rootModels)
        {
            Node = node ?? throw new ArgumentNullException(nameof(node));
            Root = root;
        }

        /// <summary>The node that was clicked: the root itself, or a menu element.</summary>
        public IElementDefinition Node { get; }

        /// <summary>The designer's document: an <see cref="IMenu"/> or an <see cref="IMenuExtension"/>.</summary>
        public IRootElement Root { get; }

        public override bool IsExtension => Root is IMenuExtension;

        public override string Caption => "Add to menu ?";

        /// <summary>Where the node is, for a user to read.</summary>
        public override string DisplayText => Node is IRootElement ? RootName : RootName + " > " + MenuDesignerTree.NameOf(Node);

        public override string CannotAddReason(ModelInfo model)
        {
            return MenuItemElementComponent.CannotAddReason(this, model);
        }

        public InstallationComponent CreateComponent(D365Project project, string menuItemName,
                                                     MenuItemType menuItemType)
        {
            return new MenuItemElementComponent(project, this, menuItemName, menuItemType);
        }
    }
}
