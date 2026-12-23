using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using Microsoft.Dynamics.Framework.Tools.ProjectSupport;
using Microsoft.Dynamics.Framework.Tools.ProjectSystem;
using Microsoft.VisualStudio.Shell.Interop;

using System;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// What was right-clicked in Solution Explorer when an add-in was started from its context menu (VSIX).
    /// Read <see cref="Current"/> from an add-in to pre-fill its parameters; it is null when the add-in was
    /// started from the Dynamics 365 menu or from a designer.
    /// </summary>
    public sealed class SolutionExplorerSelection
    {
        private SolutionExplorerSelection()
        {
        }

        /// <summary>The selection of the add-in currently running, or null.</summary>
        public static SolutionExplorerSelection Current { get; internal set; }

        public SolutionExplorerNodeKind Kind { get; private set; }

        /// <summary>The Finance and Operations project that owns the node.</summary>
        public VSProjectNode Project { get; private set; }

        /// <summary>
        /// The folder clicked, or the folder of the element clicked; null for the project node or an element at the
        /// root of the project.
        /// </summary>
        public FolderNode Folder { get; private set; }

        /// <summary>Path of <see cref="Folder"/> inside the project ("Classes", "Classes\Batch"); empty when there is none.</summary>
        public string FolderPath { get; private set; }

        /// <summary>
        /// The node to add new elements under: pass it to <c>VSProjectNode.AddModelElementsToProject(references, parentId)</c>.
        /// Visual Studio only honours it when "Organize projects by element type" is off; otherwise elements go to
        /// the folder of their type.
        /// </summary>
        public uint ParentId
        {
            get { return Folder != null ? Folder.ID : Project.ID; }
        }

        /// <summary>Name of the element clicked ("CustTable"); null unless <see cref="Kind"/> is Element.</summary>
        public string ElementName { get; private set; }

        /// <summary>Metadata type of the element clicked (typeof(AxTable), typeof(AxClass)...); null unless <see cref="Kind"/> is Element.</summary>
        public Type ElementType { get; private set; }

        /// <summary>
        /// Describes a Solution Explorer node. Returns null when the node is not one an add-in can start from:
        /// not a Finance and Operations project, or a node such as References.
        /// </summary>
        /// <param name="hierarchy">The IVsHierarchy of the selection, as Visual Studio's selection service returns it.</param>
        /// <param name="itemId">The item id of the selected node in that hierarchy.</param>
        public static SolutionExplorerSelection FromHierarchy(object hierarchy, uint itemId)
        {
            VSProjectNode project = ProjectNodeOf(hierarchy);
            if (project == null)
            {
                return null;
            }

            HierarchyNode node = project.NodeFromItemId(itemId);
            if (node == null)
            {
                return null;
            }

            var selection = new SolutionExplorerSelection { Project = project, FolderPath = string.Empty };

            if (node == project)
            {
                selection.Kind = SolutionExplorerNodeKind.Project;
                return selection;
            }

            var folder = node as FolderNode;
            if (folder != null)
            {
                selection.Kind = SolutionExplorerNodeKind.Folder;
                selection.SetFolder(folder);
                return selection;
            }

            var file = node as VSProjectFileNode;
            if (file != null && file.MetadataReference != null)
            {
                selection.Kind = SolutionExplorerNodeKind.Element;
                selection.ElementName = file.MetadataReference.Name;
                selection.ElementType = file.MetadataReference.MetadataType;
                selection.SetFolder(file.Parent as FolderNode);
                return selection;
            }

            return null;
        }

        /// <summary>
        /// The Finance and Operations project node behind a hierarchy. Visual Studio does not hand out the node itself:
        /// the selection service returns its project aggregator, a COM object wrapping the node. The node's automation
        /// object (ProjectSystem.OAVSProject) leads back to it, as it does in MetaModelUtils.Init.
        /// </summary>
        private static VSProjectNode ProjectNodeOf(object hierarchy)
        {
            var node = hierarchy as VSProjectNode;
            if (node != null)
            {
                return node;
            }

            var vsHierarchy = hierarchy as IVsHierarchy;
            object automation;
            if (vsHierarchy == null
                || vsHierarchy.GetProperty(RootItemId, (int)__VSHPROPID.VSHPROPID_ExtObject, out automation) != 0)
            {
                return null;
            }

            var project = automation as OAVSProject;
            if (project != null)
            {
                return project.Project as VSProjectNode;
            }

            // Should the automation object come back wrapped as well, find the same project among the solution's.
            var dteProject = automation as EnvDTE.Project;
            if (dteProject == null)
            {
                return null;
            }
            string uniqueName = dteProject.UniqueName;
            return CoreUtility.GetAllProjectsInSolution()
                .OfType<OAVSProject>()
                .Where(candidate => string.Equals(candidate.UniqueName, uniqueName, StringComparison.OrdinalIgnoreCase))
                .Select(candidate => candidate.Project as VSProjectNode)
                .FirstOrDefault(candidate => candidate != null);
        }

        // VSConstants.VSITEMID_ROOT, without a reference to Microsoft.VisualStudio.Shell.Framework's constants.
        private const uint RootItemId = 0xFFFFFFFE;

        private void SetFolder(FolderNode folder)
        {
            Folder = folder;
            FolderPath = folder == null ? string.Empty : (folder.VirtualNodeName ?? string.Empty).TrimEnd('\\');
        }
    }
}
