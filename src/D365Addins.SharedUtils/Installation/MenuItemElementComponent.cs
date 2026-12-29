using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Commands;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;

// Core has one too.
using IRootElement = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.IRootElement;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Puts a menu item element for a menu item in the menu node a designer add-in was started on, then adds the menu
    /// or menu extension it went into to the project.
    /// <list type="bullet">
    /// <item>Document in the project's model: added in the open designer, by its own New command, then saved.</item>
    /// <item>Otherwise: added to an extension of the menu in the project's model, reused or created, written to disk.</item>
    /// </list>
    /// </summary>
    public sealed class MenuItemElementComponent : Artifact
    {
        private readonly D365Project project;
        private readonly MenuDesignerContext target;
        private readonly string menuItemName;
        private readonly MenuItemType menuItemType;

        public MenuItemElementComponent(D365Project project, MenuDesignerContext target,
                                        string menuItemName, MenuItemType menuItemType)
            : base("Menu item element", menuItemName + " in " + target.DisplayText)
        {
            this.project = project;
            this.target = target;
            this.menuItemName = menuItemName;
            this.menuItemType = menuItemType;
            ExistingRule = ExistingArtifactRule.Keep;
        }

        /// <summary>Whether the place clicked, or the extension the element would go into, has one for the menu item.</summary>
        public override bool CheckExists()
        {
            var model = project.ModelInfo.AxModelInfo;
            if (target.BelongsTo(model))
            {
                return MenuDesignerTree.ChildElements(MenuElementPlacement.For(target).Container)
                    .OfType<IMenuElementMenuItem>()
                    .Any(x => IsOurs(x.MenuItemName, x.MenuItemType));
            }

            string extensionName = ExtensionUtils.FindInModel(MetaModelUtils.MetadataProvider.MenuExtensions, target.BaseName, model);
            return extensionName != null && MetaModelUtils.MetaModelService.GetMenuExtension(extensionName).Elements
                .Select(x => x.MenuElement)
                .OfType<AxMenuElementMenuItem>()
                .Any(x => IsOurs(x.MenuItemName, x.MenuItemType));
        }

        private bool IsOurs(string name, MenuItemType type)
        {
            return type == menuItemType && string.Equals(name, menuItemName, StringComparison.OrdinalIgnoreCase);
        }

        public override Task GenerateAsync()
        {
            var model = project.ModelInfo.AxModelInfo;
            var placement = MenuElementPlacement.For(target);
            // Read before the designer adds its own, so the generated name of the new one does not count.
            string elementName = ExtensionUtils.UniqueName(menuItemName, MenuElementNames.Taken(target));

            MetadataReference element;

            if (target.BelongsTo(model))
            {
                AddInDesigner(placement, elementName);
                target.SaveDesigner();
                element = new MetadataReference(target.RootName, target.RootType);
            }
            else
            {
                string extensionName = AddToExtension(model, placement, elementName);
                element = new MetadataReference(extensionName, typeof(AxMenuExtension));
            }

            project.AddElement(element.Name, element.MetadataType);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Why no menu item element can go on the target for a project in <paramref name="model"/>, or null: the
        /// designer's New in the designer's model, the package reference otherwise.
        /// </summary>
        public static string CannotAddReason(MenuDesignerContext target, ModelInfo model)
        {
            MenuElementPlacement placement;
            try
            {
                placement = MenuElementPlacement.For(target);
            }
            catch (InvalidOperationException ex)
            {
                return ex.Message;
            }

            if (target.BelongsTo(model))
            {
                return MenuElementPlacement.CanAdd(placement.Container) ? null : NoNewMessage(placement);
            }
            return ExtensionUtils.MissingReference(model,
                MetaModelUtils.MetaModelService.GetMenuModelInfo(target.BaseName).FirstOrDefault(),
                "menu " + target.BaseName);
        }

        private static string NoNewMessage(MenuElementPlacement placement)
        {
            return "The designer offers no New Menu Item on " + MenuElementPlacement.NameOf(placement.Container) + ".";
        }

        // ================= In the designer =================

        /// <summary>
        /// Runs the designer's New > Menu Item on the container, so it does what a click there does: a plain child in a
        /// menu designer, a MenuExtensionElement under a base node in a menu-extension designer. It goes last, then
        /// after the element clicked (<see cref="PlaceAfter"/>).
        /// </summary>
        private void AddInDesigner(MenuElementPlacement placement, string elementName)
        {
            if (MenuElementPlacement.CanAdd(placement.Container) == false)
            {
                throw new InvalidOperationException(NoNewMessage(placement));
            }

            // The new element is the one that was not there before.
            var before = new HashSet<string>(NewElementScope(placement).Select(MenuDesignerTree.NameOf),
                                             StringComparer.OrdinalIgnoreCase);

            ((ICommandProvider)placement.Container).ExecuteAdd(MenuElementPlacement.MenuItemElementClassId);

            var added = NewElementScope(placement)
                .OfType<IMenuElementMenuItem>()
                .FirstOrDefault(x => before.Contains(x.Name) == false);

            if (added == null)
            {
                throw new InvalidOperationException("The designer did not add the menu item element under " +
                    MenuElementPlacement.NameOf(placement.Container) + ".");
            }

            added.MenuItemType = menuItemType;
            added.MenuItemName = menuItemName;
            // After the menu item, in case setting it renames the element.
            added.Name = elementName;

            PlaceAfter(added, placement);
        }

        /// <summary>
        /// Where the new element can show up: under its container, and, in a menu-extension designer, among the
        /// extension's own elements in case the designer's merged list is not refreshed yet.
        /// </summary>
        private IEnumerable<IElementDefinition> NewElementScope(MenuElementPlacement placement)
        {
            var scope = MenuDesignerTree.ChildElements(placement.Container);

            var extension = target.Root as IMenuExtension;
            if (extension == null) return scope;

            return scope.Concat(extension.Elements.Cast<IMenuExtensionElement>()
                .Select(x => x.MenuElement)
                .OfType<IElementDefinition>());
        }

        /// <summary>
        /// A menu designer has no New After. A plain child is moved up by the designer's Move Up, one undo step per
        /// move. An extension's element does not move: under a base node of a menu-extension designer, its
        /// MenuExtensionElement says it follows a base element instead, as an extension written to disk does, and the
        /// designer shows it there once reopened. It stays last after an element of the extension itself.
        /// </summary>
        private static void PlaceAfter(IMenuElementMenuItem added, MenuElementPlacement placement)
        {
            var after = placement.After;
            if (after == null) return;

            var wrapper = added.MenuExtensionElement;
            if (wrapper == null)
            {
                DesignerCommands.MoveAfter(added, added.Name, MenuDesignerTree.NameOf(after),
                    () => MenuDesignerTree.ChildElements(placement.Container).Select(MenuDesignerTree.NameOf).ToList());
                return;
            }

            // An element of the extension itself is not a base element to follow.
            if (((IMenuElement)after).MenuExtensionElement != null) return;

            wrapper.PreviousSibling = MenuDesignerTree.NameOf(after);
            wrapper.PositionType = ExtensionItemPositionType.AfterItem;
        }

        // ================= In a menu extension =================

        /// <returns>The name of the extension the element went into.</returns>
        private string AddToExtension(ModelInfo model, MenuElementPlacement placement, string elementName)
        {
            ExtensionUtils.CheckReferences(model,
                MetaModelUtils.MetaModelService.GetMenuModelInfo(target.BaseName).FirstOrDefault(),
                "menu " + target.BaseName);

            var extensions = MetaModelUtils.MetadataProvider.MenuExtensions;
            string existing = ExtensionUtils.FindInModel(extensions, target.BaseName, model);
            bool created = existing == null;
            var extension = created
                ? new AxMenuExtension { Name = ExtensionUtils.NewName(extensions, target.BaseName, model.Name) }
                : MetaModelUtils.MetaModelService.GetMenuExtension(existing);

            // No name of its own: an AxMenuExtensionElement goes by the name of its MenuElement.
            extension = ExtensionUtils.Change(extension, created, model, x => x.Elements.Add(new AxMenuExtensionElement
            {
                // Empty: the menu itself.
                Parent = placement.Container is IMenuElementSubMenu ? MenuElementPlacement.NameOf(placement.Container) : null,
                PositionType = placement.After == null ? ExtensionItemPositionType.End : ExtensionItemPositionType.AfterItem,
                PreviousSibling = MenuDesignerTree.NameOf(placement.After),
                MenuElement = new AxMenuElementMenuItem
                {
                    Name = elementName,
                    MenuItemName = menuItemName,
                    MenuItemType = menuItemType,
                },
            }));
            return extension.Name;
        }
    }
}
