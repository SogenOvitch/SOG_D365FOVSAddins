using Microsoft.VisualStudio.Shell;

using System;
using System.ComponentModel.Design;
using System.IO;

using Task = System.Threading.Tasks.Task;

namespace D365Addins.Vsix
{
    /// <summary>
    /// The add-ins on the right-click menu of the X++ editor: those of D365Addins that are made for it. That menu is the one
    /// of every code editor, so they are shown for the files of X++ code only.
    /// </summary>
    internal static class CodeEditorMenu
    {
        // Keep in step with AddinsPackage.vsct.
        private static readonly Guid CommandSet = new Guid("cc9dd065-8863-44ea-89e4-af321e72ede4");
        private const int FirstAddinCommandId = 0x0200;

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await package.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
            if (commandService == null)
            {
                return;
            }

            new AddinCommands(package, AddinBridge.CodeEditorCaptions, AddinBridge.StartFromCode, CanStart)
                .AddTo(commandService, new CommandID(CommandSet, FirstAddinCommandId));

            OutputLog.Write("X++ editor menu ready.");
        }

        private static bool CanStart(int index)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            try
            {
                string path = ActiveFile();
                // Checked first, so that the add-in assembly is never loaded because of a right-click in a C# file.
                return string.Equals(Path.GetExtension(path), ".xpp", StringComparison.OrdinalIgnoreCase)
                    && AddinBridge.CanStartOnCode(index, path);
            }
            catch (Exception ex)
            {
                // An exception here would make Visual Studio treat the entry as unsupported, which hides it silently.
                OutputLog.WriteOnce("Deciding whether to show the add-ins in the editor failed", ex);
                return false;
            }
        }

        /// <summary>The file of the active window, or null.</summary>
        private static string ActiveFile()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            var visualStudio = Package.GetGlobalService(typeof(EnvDTE.DTE)) as EnvDTE.DTE;
            return visualStudio?.ActiveDocument?.FullName;
        }
    }
}
