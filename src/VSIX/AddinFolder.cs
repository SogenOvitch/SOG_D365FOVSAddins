using Microsoft.VisualStudio.Settings;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Settings;
using Microsoft.Win32;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace D365Addins.Vsix
{
    /// <summary>
    /// Makes the Finance and Operations tools find the add-ins shipped in this extension.
    ///
    /// Those tools look for add-ins in the AddinExtensions folder of their own extension and in the "add-in paths" of
    /// their current configuration. A VSIX cannot copy files outside its own folder, so the package adds its Addins
    /// folder to those paths instead. Where the paths live depends on the tools' mode:
    /// <list type="bullet">
    /// <item>compatibility mode (the usual devbox: HKLM\SOFTWARE\Microsoft\Dynamics\AX\Development, CompatibilityMode = "1"):
    /// the &lt;AddInPaths&gt; element of the configuration file (Documents\Visual Studio Dynamics 365\DynamicsDevConfig.xml).
    /// The tools keep that file in memory and save it themselves at start-up, so it is changed through their own
    /// configuration object (D365Addins' ConfigurationAddinPaths), never edited beside them;</item>
    /// <item>otherwise: Visual Studio's user settings, collection "Dynamics 365 Finance and Operations\Tools settings\AddIns",
    /// one property per folder.</item>
    /// </list>
    /// The tools read the paths once per session, when the first Dynamics 365 or designer context menu opens.
    ///
    /// The configuration file is the user's, shared by every Visual Studio (2022, 2026, the experimental instance), and
    /// the tools list an add-in once per folder holding it. So the package registers its folder only when no other
    /// one holds the add-ins already: AddinExtensions, or a folder registered by hand or by this extension elsewhere.
    /// </summary>
    internal static class AddinFolder
    {
        /// <summary>Folder of the extension holding D365Addins.dll, and nothing else: every DLL in it is loaded as an add-in.</summary>
        public const string SubFolder = "Addins";

        private const string AddinAssemblyFile = "D365Addins.dll";

        // Visual Studio settings (tools not in compatibility mode).
        private const string FinOpsToolsCollection = @"Dynamics 365 Finance and Operations\Tools settings";
        private const string FinOpsAddInsCollection = @"Dynamics 365 Finance and Operations\Tools settings\AddIns";

        // Compatibility mode and the configuration file: same lookups as the tools' Constants and ConfigurationHelper.
        private const string DevelopmentKey = @"SOFTWARE\Microsoft\Dynamics\AX\Development";
        private const string ConfigurationsKey = @"HKEY_CURRENT_USER\Software\Microsoft\Dynamics\AX7\Development\Configurations";

        // What this package registered last time, so that an update can remove the folder of the previous version.
        private const string OwnCollection = "D365Addins";
        private const string RegisteredFolderProperty = "RegisteredAddinFolder";

        public static string FullPath
        {
            get { return Path.Combine(Path.GetDirectoryName(typeof(AddinFolder).Assembly.Location), SubFolder); }
        }

        /// <summary>Registers the folder when needed; returns what was done, for the Output window.</summary>
        public static async Task<string> RegisterAsync(AsyncPackage package, CancellationToken cancellationToken)
        {
            await package.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

            WritableSettingsStore store = new ShellSettingsManager(package).GetWritableSettingsStore(SettingsScope.UserSettings);
            string previous = store.CollectionExists(OwnCollection) ? store.GetString(OwnCollection, RegisteredFolderProperty, string.Empty) : string.Empty;
            bool compatibilityMode = IsCompatibilityMode();

            // On a development machine the add-in project copies its DLL into the tools' own AddinExtensions folder.
            // Registering this folder as well would list every add-in twice.
            string deployedCopy = FindDeployedCopy();

            // Same reason: a folder holding the add-ins that is already registered, by hand or by this extension in
            // another Visual Studio, is used as it is.
            string registeredCopy = null;
            if (deployedCopy == null)
            {
                IEnumerable<string> folders = compatibilityMode
                    ? await AddinBridge.ConfigurationAddinPathsAsync(package)
                    : SettingsFolders(store);
                registeredCopy = FindOtherRegistration(folders, FullPath, previous);
            }

            string wanted = deployedCopy == null && registeredCopy == null ? FullPath : string.Empty;

            string location;
            if (compatibilityMode)
            {
                await AddinBridge.UpdateConfigurationAddinPathsAsync(package, previous, wanted);
                location = CurrentConfigurationFile() ?? "the Finance and Operations configuration";
            }
            else
            {
                location = RegisterInSettings(store, previous, wanted);
            }

            await package.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            if (location == null)
            {
                // Nothing could be written: keep the previous record so that its folder is still removed next time.
                return "Add-in folder not registered yet: the Finance and Operations tools have not created their configuration "
                       + "for this Visual Studio. It will be registered at the next start.";
            }

            if (!store.CollectionExists(OwnCollection))
            {
                store.CreateCollection(OwnCollection);
            }
            store.SetString(OwnCollection, RegisteredFolderProperty, wanted);

            if (deployedCopy != null)
            {
                return "Add-in folder not registered: the add-ins are already deployed in " + deployedCopy + ".";
            }
            if (registeredCopy != null)
            {
                return "Add-in folder not registered: " + location + " already has the add-ins in " + registeredCopy
                       + " (registered by hand, or by this extension in another Visual Studio).";
            }
            return "Add-in folder " + wanted + " registered in " + location + ".";
        }

        /// <summary>
        /// The first of <paramref name="folders"/> holding D365Addins.dll, other than this extension's own folder
        /// (<paramref name="own"/>) and the one it registered before (<paramref name="previous"/>, the folder of an
        /// earlier version until the update removes it); null if there is none.
        /// </summary>
        internal static string FindOtherRegistration(IEnumerable<string> folders, string own, string previous)
        {
            return folders.FirstOrDefault(folder => !string.IsNullOrWhiteSpace(folder)
                                                    && !SamePath(folder, own)
                                                    && !SamePath(folder, previous)
                                                    && HoldsAddinAssembly(folder));
        }

        private static bool HoldsAddinAssembly(string folder)
        {
            try
            {
                return File.Exists(Path.Combine(folder.Trim(), AddinAssemblyFile));
            }
            catch (ArgumentException)
            {
                // Characters not allowed in a path.
                return false;
            }
        }

        /// <summary>The same test as the tools (Constants.CompatibilityMode): a string value "1".</summary>
        private static bool IsCompatibilityMode()
        {
            using (RegistryKey machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (RegistryKey development = machine.OpenSubKey(DevelopmentKey))
            {
                int mode;
                return development != null
                       && int.TryParse(development.GetValue("CompatibilityMode") as string, out mode)
                       && mode == 1;
            }
        }

        /// <summary>The tools' current configuration file (compatibility mode), for messages; null if not found.</summary>
        private static string CurrentConfigurationFile()
        {
            string name = Registry.GetValue(ConfigurationsKey, "CurrentConfig", null) as string;
            string file = string.IsNullOrEmpty(name) ? null : Registry.GetValue(ConfigurationsKey, name, null) as string;
            return string.IsNullOrEmpty(file) || !File.Exists(file) ? null : file;
        }

        /// <summary>Not compatibility mode: the folders in Visual Studio's user settings.</summary>
        private static IEnumerable<string> SettingsFolders(WritableSettingsStore store)
        {
            return store.CollectionExists(FinOpsAddInsCollection) ? store.GetPropertyNames(FinOpsAddInsCollection) : Enumerable.Empty<string>();
        }

        /// <summary>Not compatibility mode: Visual Studio's user settings. Null when the tools have not created them yet.</summary>
        private static string RegisterInSettings(WritableSettingsStore store, string previous, string wanted)
        {
            // The tools create these settings the first time they run in a Visual Studio, and copy older values into
            // them only when they find them missing. Creating the collection first would cancel that.
            if (!store.CollectionExists(FinOpsToolsCollection))
            {
                return null;
            }

            if (previous.Length > 0
                && !string.Equals(previous, wanted, StringComparison.OrdinalIgnoreCase)
                && store.CollectionExists(FinOpsAddInsCollection)
                && store.PropertyExists(FinOpsAddInsCollection, previous))
            {
                store.DeleteProperty(FinOpsAddInsCollection, previous);
            }

            if (wanted.Length > 0)
            {
                if (!store.CollectionExists(FinOpsAddInsCollection))
                {
                    store.CreateCollection(FinOpsAddInsCollection);
                }
                if (!store.PropertyExists(FinOpsAddInsCollection, wanted))
                {
                    store.SetString(FinOpsAddInsCollection, wanted, string.Empty);
                }
            }
            return "Visual Studio settings";
        }

        private static bool SamePath(string a, string b)
        {
            return string.Equals(a.Trim().TrimEnd('\\'), b.Trim().TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The D365Addins.dll in the AddinExtensions folder of the Finance and Operations extension, or null.</summary>
        private static string FindDeployedCopy()
        {
            try
            {
                string ide = Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName);
                string extensions = Path.Combine(ide, "Extensions");
                if (!Directory.Exists(extensions))
                {
                    return null;
                }

                return Directory.EnumerateDirectories(extensions)
                    .Select(folder => Path.Combine(folder, "AddinExtensions", AddinAssemblyFile))
                    .FirstOrDefault(File.Exists);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception)
            {
                return null;
            }
        }
    }
}
