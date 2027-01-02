using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

using System;
using System.ComponentModel.Design;
using System.Runtime.InteropServices;

using Task = System.Threading.Tasks.Task;

namespace D365Addins.Vsix
{
    /// <summary>
    /// The submenu of Solution Explorer's context menu named after BrandMenuCaption (Branding.props). It is shown on
    /// the project, folder and element nodes of Finance and Operations projects, lists the add-ins of D365Addins, and
    /// starts the one chosen with the node that was right-clicked.
    /// </summary>
    internal sealed class SolutionExplorerMenu
    {
        // Keep in step with AddinsPackage.vsct.
        private static readonly Guid CommandSet = new Guid("cc9dd065-8863-44ea-89e4-af321e72ede4");
        private const int FirstAddinCommandId = 0x0100;
        private const int SubMenuId = 0x1000;

        // The project type of .rnrproj projects (VSProjectFactory in the Finance and Operations tools).
        private const string FinOpsProjectKind = "{FC65038C-1B2F-41E1-A629-BED71D161FFF}";

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await package.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
            if (commandService == null)
            {
                return;
            }

            var menu = new SolutionExplorerMenu();

            // A submenu has no action of its own; the command exists so that its visibility can be decided.
            var subMenu = new OleMenuCommand((sender, e) => { }, new CommandID(CommandSet, SubMenuId));
            subMenu.BeforeQueryStatus += menu.OnQuerySubMenu;
            commandService.AddCommand(subMenu);

            new AddinCommands(package, AddinBridge.Captions, StartAddin).AddTo(commandService, new CommandID(CommandSet, FirstAddinCommandId));

            OutputLog.Write("Solution Explorer menu ready.");
        }

        private void OnQuerySubMenu(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            var command = (OleMenuCommand)sender;
            string decision;
            bool visible = false;
            try
            {
                object hierarchy;
                uint itemId;
                string notHere = DescribeSelection(out hierarchy, out itemId);
                if (notHere != null)
                {
                    decision = "Menu hidden: " + notHere + ".";
                }
                else if (CanStartOn(hierarchy, itemId))
                {
                    visible = true;
                    decision = "Menu shown (item " + itemId + " of " + hierarchy.GetType().FullName + ").";
                }
                else
                {
                    decision = "Menu hidden: the add-ins do not handle item " + itemId + " of " + hierarchy.GetType().FullName + ".";
                }
            }
            catch (Exception ex)
            {
                // An exception here would make Visual Studio treat the menu as unsupported, which hides it silently.
                OutputLog.WriteOnce("Deciding whether to show the menu failed", ex);
                decision = "Menu hidden: error (see above).";
            }

            command.Visible = visible;
            command.Enabled = visible;
            OutputLog.WriteWhenChanged(decision);
        }

        private static void StartAddin(int index)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            object hierarchy;
            uint itemId;
            if (DescribeSelection(out hierarchy, out itemId) == null)
            {
                AddinBridge.Start(index, hierarchy, itemId);
            }
        }

        private static bool CanStartOn(object hierarchy, uint itemId)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            try
            {
                return AddinBridge.CanStartOn(hierarchy, itemId);
            }
            catch (Exception ex)
            {
                OutputLog.WriteOnce("Reading the selected node failed", ex);
                return false;
            }
        }

        /// <summary>
        /// The single node selected in Solution Explorer, when it belongs to a Finance and Operations project; otherwise
        /// why not, in words for the Output window. Checked here, with Visual Studio's own interfaces, so that the
        /// add-in assembly (and with it the Finance and Operations assemblies) is never loaded because of a right-click
        /// on a C# project.
        /// </summary>
        /// <returns>Null when the selection is usable.</returns>
        private static string DescribeSelection(out object hierarchy, out uint itemId)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            hierarchy = null;
            itemId = VSConstants.VSITEMID_NIL;

            var monitor = Package.GetGlobalService(typeof(SVsShellMonitorSelection)) as IVsMonitorSelection;
            if (monitor == null)
            {
                return "no selection service";
            }

            IntPtr hierarchyPointer = IntPtr.Zero;
            IntPtr containerPointer = IntPtr.Zero;
            try
            {
                IVsMultiItemSelect multiSelect;
                int result = monitor.GetCurrentSelection(out hierarchyPointer, out itemId, out multiSelect, out containerPointer);
                if (ErrorHandler.Failed(result))
                {
                    return "reading the selection failed (0x" + result.ToString("X8") + ")";
                }
                if (multiSelect != null || itemId == VSConstants.VSITEMID_SELECTION)
                {
                    return "several items selected";
                }
                if (hierarchyPointer == IntPtr.Zero || itemId == VSConstants.VSITEMID_NIL)
                {
                    return "nothing selected in a project (item " + itemId + ")";
                }

                object selectedObject = Marshal.GetObjectForIUnknown(hierarchyPointer);
                var selected = selectedObject as IVsHierarchy;
                if (selected == null)
                {
                    return "the selection is not a hierarchy (" + (selectedObject == null ? "null" : selectedObject.GetType().FullName) + ")";
                }

                string kind = ProjectKind(selected);
                if (!string.Equals(kind, FinOpsProjectKind, StringComparison.OrdinalIgnoreCase))
                {
                    return "not a Finance and Operations project (kind " + (kind ?? "unknown") + ", " + selected.GetType().FullName + ")";
                }

                hierarchy = selected;
                return null;
            }
            finally
            {
                if (hierarchyPointer != IntPtr.Zero)
                {
                    Marshal.Release(hierarchyPointer);
                }
                if (containerPointer != IntPtr.Zero)
                {
                    Marshal.Release(containerPointer);
                }
            }
        }

        /// <summary>The project type of the hierarchy (EnvDTE Project.Kind), or null when it has none, e.g. the solution.</summary>
        private static string ProjectKind(IVsHierarchy hierarchy)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            object automationObject;
            if (ErrorHandler.Failed(hierarchy.GetProperty(VSConstants.VSITEMID_ROOT, (int)__VSHPROPID.VSHPROPID_ExtObject, out automationObject)))
            {
                return null;
            }

            var project = automationObject as EnvDTE.Project;
            return project == null ? null : project.Kind;
        }
    }
}
