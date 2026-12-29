using Microsoft.Dynamics.Framework.Tools.Extensibility;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The door VSIX uses to offer this assembly's add-ins on Solution Explorer's context menu.
    /// Every main-menu add-in of the assembly is offered: adding a MainMenuAddIn class is enough, nothing
    /// has to be declared in the VSIX. Its signatures use plain types only, so the VSIX needs no reference
    /// to the Finance and Operations assemblies.
    /// </summary>
    public static class SolutionExplorerAddins
    {
        private static List<IMainMenu> addins;

        private static List<IMainMenu> Addins
        {
            get
            {
                if (addins == null)
                {
                    addins = typeof(SolutionExplorerAddins).Assembly.GetTypes()
                        .Where(type => type.IsClass && !type.IsAbstract && typeof(IMainMenu).IsAssignableFrom(type))
                        .Select(type => (IMainMenu)Activator.CreateInstance(type))
                        .OrderBy(addin => (addin as ISolutionExplorerAddin)?.SolutionExplorerOrder ?? int.MaxValue)
                        .ThenBy(CaptionOf, StringComparer.CurrentCultureIgnoreCase)
                        .ToList();
                }
                return addins;
            }
        }

        /// <summary>Menu texts of the add-ins, in menu order. The position in this list identifies the add-in.</summary>
        public static IList<string> Captions
        {
            get { return Addins.Select(CaptionOf).ToList(); }
        }

        private static string CaptionOf(IMainMenu addin)
        {
            return (addin as ISolutionExplorerAddin)?.SolutionExplorerCaption ?? addin.Caption;
        }

        /// <summary>True when the node is one an add-in can start from (project, folder or element of an F&amp;O project).</summary>
        public static bool CanStartOn(object hierarchy, uint itemId)
        {
            return SolutionExplorerSelection.FromHierarchy(hierarchy, itemId) != null;
        }

        /// <summary>
        /// Runs an add-in as if it had been chosen in Dynamics 365 &gt; Addins, with
        /// <see cref="SolutionExplorerSelection.Current"/> describing the node for as long as it runs.
        /// </summary>
        public static void Start(int index, object hierarchy, uint itemId)
        {
            if (index < 0 || index >= Addins.Count)
            {
                return;
            }

            SolutionExplorerSelection.Current = SolutionExplorerSelection.FromHierarchy(hierarchy, itemId);
            try
            {
                Addins[index].OnClick(new AddinEventArgs());
            }
            finally
            {
                SolutionExplorerSelection.Current = null;
            }
        }
    }
}
