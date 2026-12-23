using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;

using System;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Where a Menu Function Button goes for a clicked control: into it when it can hold one, otherwise right after it
    /// in its container.
    /// </summary>
    public sealed class MenuFunctionButtonPlacement
    {
        /// <summary>The designer's id for a Menu Function Button, as its New commands know it.</summary>
        public static readonly Guid MenuFunctionButtonClassId =
            Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms.FormMenuFunctionButtonControl.DomainClassId;

        private MenuFunctionButtonPlacement(IElementDefinition container, IFormControl after)
        {
            Container = container;
            After = after;
        }

        /// <summary>A control, or the Design node.</summary>
        public IElementDefinition Container { get; }

        /// <summary>The control the button follows, or null to put it last in <see cref="Container"/>.</summary>
        public IFormControl After { get; }

        public static MenuFunctionButtonPlacement For(FormDesignerContext target)
        {
            if (Accepts(target.Control, target))
            {
                return new MenuFunctionButtonPlacement(target.Control, null);
            }

            var container = FormDesignerTree.ContainerOf(target.Control, target.Design);
            if (container != null && Accepts(container, target))
            {
                return new MenuFunctionButtonPlacement(container, target.Control);
            }

            throw new InvalidOperationException("Neither " + target.Control.Name +
                " nor its container can hold a menu function button: start from a button group, group, grid, " +
                "tab page or menu button, or from a control in one.");
        }

        /// <summary>
        /// Whether a Menu Function Button can go right under the element. Visual Studio's own rule, from the
        /// <c>[ValidChildren]</c> of its form model: button group, menu button and grid list it, group, tab page and
        /// design take anything but a tab page, an action pane tab or a separator, and nothing else takes it (action
        /// pane, action pane tab, tab, table...). Its exceptions: a group or grid bound to a field group, and the
        /// design of a list page, take no control at all.
        /// </summary>
        /// <remarks>
        /// Not <c>IFormControlCollection</c>: every container is one, those listed as refusing too.
        /// </remarks>
        public static bool Accepts(object element, FormDesignerContext target)
        {
            if (element is IFormButtonGroupControl || element is IFormMenuButtonControl || element is IFormTabPageControl)
            {
                return true;
            }
            if (element is IFormGroupControl group)
            {
                return string.IsNullOrEmpty(group.DataGroup);
            }
            if (element is IFormGridControl grid)
            {
                return string.IsNullOrEmpty(grid.DataGroup);
            }
            if (element is IFormDesign)
            {
                var form = MetaModelUtils.MetaModelService.GetForm(target.BaseName);
                return form == null || form.FormTemplate != FormTemplate_ITxt.ListPage;
            }
            return false;
        }

        public static string NameOf(IElementDefinition element)
        {
            return element is IFormDesign ? "the design" : (element as INamedElement)?.Name;
        }
    }
}
