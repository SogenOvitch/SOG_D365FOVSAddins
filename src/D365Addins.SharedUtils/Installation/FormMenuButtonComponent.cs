using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Commands;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Puts a Menu Function Button for a menu item on the form control a designer add-in was started on, then adds the
    /// form or form extension it went into to the project.
    /// <list type="bullet">
    /// <item>Document in the project's model: added in the open designer, by its own New command, then saved.</item>
    /// <item>Otherwise: added to an extension of the form in the project's model, reused or created, written to disk.</item>
    /// </list>
    /// </summary>
    public sealed class FormMenuButtonComponent : Artifact
    {
        private readonly D365Project project;
        private readonly FormDesignerContext target;
        private readonly string menuItemName;
        private readonly MenuItemType menuItemType;

        public FormMenuButtonComponent(D365Project project, FormDesignerContext target,
                                       string menuItemName, MenuItemType menuItemType)
            : base("Menu function button", menuItemName + " on " + target.DisplayText)
        {
            this.project = project;
            this.target = target;
            this.menuItemName = menuItemName;
            this.menuItemType = menuItemType;
            ExistingRule = ExistingArtifactRule.Keep;
        }

        /// <summary>Whether the place clicked, or the extension the button would go into, has one for the menu item.</summary>
        public override bool CheckExists()
        {
            var model = project.ModelInfo.AxModelInfo;
            if (target.BelongsTo(model))
            {
                return FormDesignerTree.ChildControls(MenuFunctionButtonPlacement.For(target).Container)
                    .OfType<IFormMenuFunctionButtonControl>()
                    .Any(x => IsOurs(x.MenuItemName, x.MenuItemType));
            }

            string extensionName = ExtensionUtils.FindInModel(MetaModelUtils.MetadataProvider.FormExtensions, target.BaseName, model);
            return extensionName != null && MetaModelUtils.MetaModelService.GetFormExtension(extensionName).Controls
                .Select(x => x.FormControl)
                .OfType<AxFormMenuFunctionButtonControl>()
                .Any(x => IsOurs(x.MenuItemName, x.MenuItemType));
        }

        private bool IsOurs(string name, MenuItemType type)
        {
            return type == menuItemType && string.Equals(name, menuItemName, StringComparison.OrdinalIgnoreCase);
        }

        public override Task GenerateAsync()
        {
            var model = project.ModelInfo.AxModelInfo;
            var placement = MenuFunctionButtonPlacement.For(target);
            // Read before the designer adds its own, so the generated name of the new one does not count.
            var taken = FormControlNames.Taken(target);
            string buttonName = ExtensionUtils.UniqueName(menuItemName, taken);

            MetadataReference element;

            if (target.BelongsTo(model))
            {
                AddInDesigner(placement, buttonName);
                target.SaveDesigner();
                element = new MetadataReference(target.RootName, target.RootType);
            }
            else
            {
                string extensionName = AddToExtension(model, placement, buttonName);
                element = new MetadataReference(extensionName, typeof(AxFormExtension));
            }

            project.AddElement(element.Name, element.MetadataType);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Why no button can go on the target for a project in <paramref name="model"/>, or null: the placement, the
        /// designer's New in the designer's model, the package reference otherwise.
        /// </summary>
        public static string CannotAddReason(FormDesignerContext target, ModelInfo model)
        {
            MenuFunctionButtonPlacement placement;
            try
            {
                placement = MenuFunctionButtonPlacement.For(target);
            }
            catch (InvalidOperationException ex)
            {
                return ex.Message;
            }

            if (target.BelongsTo(model))
            {
                return CommandTargetOf(placement) == null ? NoNewMessage(placement) : null;
            }
            return ExtensionUtils.MissingReference(model,
                MetaModelUtils.MetaModelService.GetFormModelInfo(target.BaseName).FirstOrDefault(),
                "form " + target.BaseName);
        }

        // ================= In the designer =================

        /// <summary>
        /// The node to run New > Menu Function Button on, or null when there is none. After a control: in a
        /// form-extension designer a base control offers New After, which inserts right after it. Elsewhere, the
        /// container's New, which puts the button last.
        /// </summary>
        private static object CommandTargetOf(MenuFunctionButtonPlacement placement)
        {
            var id = MenuFunctionButtonPlacement.MenuFunctionButtonClassId;

            if (placement.After != null && DesignerCommands.CanAdd(placement.After, id)) return placement.After;
            return DesignerCommands.CanAdd(placement.Container, id) ? placement.Container : null;
        }

        private static string NoNewMessage(MenuFunctionButtonPlacement placement)
        {
            return "The designer offers no New Menu Function Button on " +
                MenuFunctionButtonPlacement.NameOf(placement.Container) + ".";
        }

        /// <summary>
        /// Runs the designer's New > Menu Function Button, so it does what a click there does: a plain child in a
        /// form designer, a FormExtensionControl under a base container in a form-extension designer. A plain child
        /// that went last is then moved up to right after the control clicked.
        /// </summary>
        private void AddInDesigner(MenuFunctionButtonPlacement placement, string buttonName)
        {
            object commandTarget = CommandTargetOf(placement)
                ?? throw new InvalidOperationException(NoNewMessage(placement));

            // The new button is the one that was not there before.
            var scopes = new List<IElementDefinition> { placement.Container };
            if (placement.After != null) scopes.Add(placement.After);

            var before = new HashSet<string>(scopes.SelectMany(FormDesignerTree.ChildControls).Select(x => x.Name),
                                             StringComparer.OrdinalIgnoreCase);

            ((ICommandProvider)commandTarget).ExecuteAdd(MenuFunctionButtonPlacement.MenuFunctionButtonClassId);

            var button = scopes.SelectMany(FormDesignerTree.ChildControls)
                .OfType<IFormMenuFunctionButtonControl>()
                .FirstOrDefault(x => before.Contains(x.Name) == false);

            if (button == null)
            {
                throw new InvalidOperationException("The designer did not add the button under " +
                    MenuFunctionButtonPlacement.NameOf(placement.Container) + ".");
            }

            button.MenuItemType = menuItemType;
            button.MenuItemName = menuItemName;
            // After the menu item, in case setting it renames the button.
            button.Name = buttonName;

            // A form designer has no New After: the button went last, and Move Up takes it after the control clicked.
            // Not for one in a FormExtensionControl: New After placed it, or the control clicked is the extension's
            // own, which the designer does not let move.
            if (placement.After != null && commandTarget == placement.Container && !(button.ParentElement is IFormExtensionControl))
            {
                DesignerCommands.MoveAfter(button, button.Name, placement.After.Name,
                    () => FormDesignerTree.ChildControls(placement.Container).Select(x => x.Name).ToList());
            }
        }

        // ================= In a form extension =================

        /// <returns>The name of the extension the button went into.</returns>
        private string AddToExtension(ModelInfo model, MenuFunctionButtonPlacement placement, string buttonName)
        {
            ExtensionUtils.CheckReferences(model,
                MetaModelUtils.MetaModelService.GetFormModelInfo(target.BaseName).FirstOrDefault(),
                "form " + target.BaseName);

            bool created;
            var extension = FormExtensionUtils.FindOrNew(target.BaseName, model, out created);

            extension = ExtensionUtils.Change(extension, created, model, x => x.Controls.Add(new AxFormExtensionControl
            {
                Name = FormExtensionUtils.NewControlName(x),
                // Empty: the design itself.
                Parent = placement.Container is IFormDesign ? null : MenuFunctionButtonPlacement.NameOf(placement.Container),
                PositionType = placement.After == null ? ExtensionItemPositionType.End : ExtensionItemPositionType.AfterItem,
                PreviousSibling = placement.After?.Name,
                FormControl = new AxFormMenuFunctionButtonControl
                {
                    Name = buttonName,
                    MenuItemName = menuItemName,
                    MenuItemType = menuItemType,
                },
            }));
            return extension.Name;
        }
    }
}
