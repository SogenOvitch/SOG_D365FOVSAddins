using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;

using System;
using System.Runtime.InteropServices;
using System.Threading;

using Task = System.Threading.Tasks.Task;

namespace D365Addins.Vsix
{
    /// <summary>
    /// Installs the add-ins (D365Addins.dll, in the Addins folder of this extension) and offers them on
    /// Solution Explorer's context menu for Finance and Operations projects, and on that of the X++ editor.
    /// </summary>
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    // Name and description shown in Help > About: Branding.props.
    [InstalledProductRegistration(AddinResources.BrandProductName, AddinResources.BrandDescription, "1.0")]
    [Guid(PackageGuidString)]
    // The second number is the menu version: raise it whenever AddinsPackage.vsct changes, otherwise Visual Studio
    // keeps the menus it merged before.
    [ProvideMenuResource("Menus.ctmenu", 5)]
    // Lets Visual Studio find D365Addins.dll when this package first calls into it.
    [ProvideBindingPath(SubPath = AddinFolder.SubFolder)]
    // Loaded at start-up, in the background: the add-in folder has to be registered before the Finance and
    // Operations tools list their add-ins, which they do once per session, the first time one of their menus opens.
    [ProvideAutoLoad(VSConstants.UICONTEXT.NoSolution_string, PackageAutoLoadFlags.BackgroundLoad)]
    [ProvideAutoLoad(VSConstants.UICONTEXT.SolutionExists_string, PackageAutoLoadFlags.BackgroundLoad)]
    public sealed class AddinsPackage : AsyncPackage
    {
        public const string PackageGuidString = "6f912369-c0da-4b30-8972-a048c4c58dcd";

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            OutputLog.Write(AddinResources.BrandProductName + " " + typeof(AddinsPackage).Assembly.GetName().Version + " loaded from "
                            + System.IO.Path.GetDirectoryName(typeof(AddinsPackage).Assembly.Location));
            await SolutionExplorerMenu.InitializeAsync(this);
            await CodeEditorMenu.InitializeAsync(this);

            // After the menu: registering waits for the Finance and Operations tools to load their configuration.
            try
            {
                OutputLog.Write(await AddinFolder.RegisterAsync(this, cancellationToken));
            }
            catch (Exception ex)
            {
                await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
                OutputLog.WriteOnce("Registering the add-in folder failed", ex);
            }
        }
    }
}
