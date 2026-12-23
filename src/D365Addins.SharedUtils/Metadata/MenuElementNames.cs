using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>The names menu elements already have, so a new one gets its own.</summary>
    public static class MenuElementNames
    {
        /// <summary>
        /// The names of the elements of the menu, of every extension of it, and of the designer's tree, which also has
        /// those not saved yet. Case is ignored, as for element names everywhere.
        /// </summary>
        public static ISet<string> Taken(MenuDesignerContext target)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddAll(names, MetaModelUtils.MetaModelService.GetMenu(target.BaseName)?.Elements);

            foreach (string extensionName in ExtensionUtils.NamesOf(MetaModelUtils.MetadataProvider.MenuExtensions, target.BaseName))
            {
                var extension = MetaModelUtils.MetaModelService.GetMenuExtension(extensionName);
                if (extension == null) continue;

                AddAll(names, extension.Elements.Select(x => x.MenuElement));
            }

            foreach (string name in MenuDesignerTree.AllElements(target.Root).Select(MenuDesignerTree.NameOf))
            {
                if (name != null) names.Add(name);
            }
            return names;
        }

        private static void AddAll(ISet<string> names, IEnumerable<AxMenuElement> elements)
        {
            if (elements == null) return;

            foreach (var element in elements.Where(x => x != null))
            {
                names.Add(element.Name);
                AddAll(names, (element as AxMenuElementSubMenu)?.Elements);
            }
        }
    }
}
