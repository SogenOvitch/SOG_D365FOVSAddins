using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>Walks a menu designer's tree the way the designer shows it.</summary>
    public static class MenuDesignerTree
    {
        /// <summary>
        /// The elements right under a node: the menu, the menu extension or a submenu. Under a base node of a
        /// menu-extension designer, those the extensions add come too (<c>GetIntegratedElementsList</c>), each taken
        /// out of its <see cref="IMenuExtensionElement"/> should it come wrapped.
        /// </summary>
        public static IEnumerable<IElementDefinition> ChildElements(IElementDefinition node)
        {
            if (node == null) yield break;

            foreach (object child in node.VisualChildren)
            {
                var element = child as IMenuElement ?? (child as IMenuExtensionElement)?.MenuElement;
                if (element is IElementDefinition definition) yield return definition;
            }
        }

        /// <summary>Every element under a node, depth first.</summary>
        public static IEnumerable<IElementDefinition> AllElements(IElementDefinition node)
        {
            foreach (var element in ChildElements(node))
            {
                yield return element;

                foreach (var descendant in AllElements(element))
                {
                    yield return descendant;
                }
            }
        }

        /// <summary>
        /// The node an element is shown under: the root or a submenu. Found from the root, as an element that an
        /// extension added only knows its container by name. Null for the root itself, or when not found.
        /// </summary>
        public static IElementDefinition ContainerOf(IElementDefinition element, IRootElement root)
        {
            if (element is IRootElement) return null;

            string name = NameOf(element);
            var rootNode = (IElementDefinition)root;

            return new[] { rootNode }.Concat(AllElements(rootNode))
                .FirstOrDefault(x => ChildElements(x).Any(child =>
                    string.Equals(NameOf(child), name, StringComparison.OrdinalIgnoreCase)));
        }

        public static string NameOf(object node)
        {
            return (node as INamedElement)?.Name;
        }
    }
}
