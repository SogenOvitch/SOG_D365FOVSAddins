using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;

using System;
using System.Collections.Generic;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The form control a designer add-in was started on, with the document of that designer: the form, or the form
    /// extension. A wizard can put a Menu Function Button there for the menu item it creates.
    /// </summary>
    /// <remarks>
    /// Works from the designer's automation objects rather than from <see cref="MetaModelUtils.CurrentForm"/>: a
    /// control that a form extension added is in no <c>AxForm</c>.
    /// </remarks>
    public sealed class FormDesignerContext : DesignerContext, IMenuItemTarget
    {
        public FormDesignerContext(IFormControl control, IRootElement root, string baseFormName,
                                   IEnumerable<ModelInfo> rootModels)
            : base(root?.Name, root is IFormExtension ? typeof(AxFormExtension) : typeof(AxForm), baseFormName, rootModels)
        {
            Control = control ?? throw new ArgumentNullException(nameof(control));
            Root = root;
        }

        /// <summary>The control that was clicked.</summary>
        public IFormControl Control { get; }

        /// <summary>The designer's document: an <see cref="IForm"/> or an <see cref="IFormExtension"/>.</summary>
        public IRootElement Root { get; }

        public override bool IsExtension => Root is IFormExtension;

        /// <summary>
        /// The Design node of the designer. In a form-extension designer it is the base form's, showing the base
        /// controls with those of the extensions merged in.
        /// </summary>
        public IFormDesign Design => (Root as IForm)?.FormDesign ?? (Root as IFormExtension)?.FormDesign;

        public override string Caption => "Add button ?";

        /// <summary>Where the control is, for a user to read.</summary>
        public override string DisplayText => RootName + " > " + Control.Name;

        public override string CannotAddReason(ModelInfo model)
        {
            return FormMenuButtonComponent.CannotAddReason(this, model);
        }

        public InstallationComponent CreateComponent(D365Project project, string menuItemName,
                                                     MenuItemType menuItemType)
        {
            return new FormMenuButtonComponent(project, this, menuItemName, menuItemType);
        }
    }
}
