using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>Walks a form designer's tree the way the designer shows it.</summary>
    public static class FormDesignerTree
    {
        /// <summary>
        /// The controls right under an element. Under a base container of a form-extension designer, those the
        /// extensions add come too (<c>FormControlWithChildren.Children</c> merges them in).
        /// </summary>
        public static IEnumerable<IFormControl> ChildControls(IElementDefinition element)
        {
            if (element == null) yield break;

            foreach (object child in element.VisualChildren)
            {
                var control = child as IFormControl ?? (child as IFormExtensionControl)?.FormControl;
                if (control != null) yield return control;
            }
        }

        /// <summary>Every control under an element, depth first.</summary>
        public static IEnumerable<IFormControl> AllControls(IElementDefinition element)
        {
            foreach (var control in ChildControls(element))
            {
                yield return control;

                foreach (var descendant in AllControls(control))
                {
                    yield return descendant;
                }
            }
        }

        /// <summary>
        /// The container a control is shown under: a control, or the Design node. A control added by a form extension
        /// is embedded in its <see cref="IFormExtensionControl"/>, whose Parent names the container (empty: the design).
        /// </summary>
        public static IElementDefinition ContainerOf(IFormControl control, IFormDesign design)
        {
            var parent = control.ParentElement;

            if (parent is IFormExtensionControl extensionControl)
            {
                if (string.IsNullOrEmpty(extensionControl.Parent)) return design;

                return AllControls(design).FirstOrDefault(x =>
                    string.Equals(x.Name, extensionControl.Parent, StringComparison.OrdinalIgnoreCase));
            }
            return parent;
        }

        /// <summary>
        /// Selects a node of a form or form-extension designer, its containers expanded: the Design when
        /// <paramref name="controlName"/> is null, else the control of that name. Nothing when it is not there.
        /// </summary>
        public static void Select(IElementDefinition root, string controlName)
        {
            var design = (root as IForm)?.FormDesign ?? (root as IFormExtension)?.FormDesign;
            if (design == null) return;

            IElementDefinition node = controlName == null
                ? design
                : (IElementDefinition)AllControls(design).FirstOrDefault(x =>
                    string.Equals(x.Name, controlName, StringComparison.OrdinalIgnoreCase));
            if (node == null) return;

            for (var container = node; container is IFormControl control; )
            {
                container = ContainerOf(control, design);
                if (container != null) container.IsExpanded = true;
            }
            node.IsExpanded = true;
            node.IsSingleSelected = true;
        }
    }
}
