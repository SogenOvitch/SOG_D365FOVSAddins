using Microsoft.Dynamics.Framework.Tools.Configuration;
using Microsoft.Dynamics.Framework.Tools.Core.Configuration;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using IAsyncServiceProvider = Microsoft.VisualStudio.Shell.IAsyncServiceProvider;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The add-in folders of the Finance and Operations tools' configuration file (compatibility mode), read and changed
    /// through the tools' own configuration object, for VSIX.
    ///
    /// The tools read that file once and keep it; on a usual devbox they also save it right after reading it, at
    /// start-up. Editing the file beside them collides with that save, and an edit made after they read it is unseen
    /// until the next start (their options pages even write their copy back over it). Through their object, they have
    /// finished loading, the change is part of what they use in this session, and they write the file themselves.
    /// Signatures use plain types only, so the VSIX needs no reference to the Finance and Operations assemblies.
    /// </summary>
    public static class ConfigurationAddinPaths
    {
        /// <summary>The folders of the configuration's add-in paths, once the tools have loaded it.</summary>
        public static async Task<IList<string>> GetAsync(IAsyncServiceProvider serviceProvider)
        {
            DevelopmentConfiguration configuration = await LoadAsync(serviceProvider);
            return (configuration.AddInPaths ?? Enumerable.Empty<string>()).ToList();
        }

        /// <summary>
        /// Removes <paramref name="previous"/> from the add-in paths and adds <paramref name="wanted"/> (either may be
        /// empty). When that changes anything, the tools save their configuration. Returns whether it changed.
        /// </summary>
        public static async Task<bool> UpdateAsync(IAsyncServiceProvider serviceProvider, string previous, string wanted)
        {
            DevelopmentConfiguration configuration = await LoadAsync(serviceProvider);
            List<string> paths = (configuration.AddInPaths ?? Enumerable.Empty<string>()).ToList();
            bool changed = false;

            if (previous.Length > 0 && !SamePath(previous, wanted))
            {
                changed = paths.RemoveAll(path => SamePath(path, previous)) > 0;
            }
            if (wanted.Length > 0 && !paths.Any(path => SamePath(path, wanted)))
            {
                paths.Add(wanted);
                changed = true;
            }

            if (changed)
            {
                // An array, as the tools' serializer reads it; written the same way (checked).
                configuration.AddInPaths = paths.ToArray();
                ConfigurationHelper.WriteCurrentConfiguration();
            }
            return changed;
        }

        private static async Task<DevelopmentConfiguration> LoadAsync(IAsyncServiceProvider serviceProvider)
        {
            // Asking for the configuration service loads the tools' package if needed. In compatibility mode the
            // service is built around ConfigurationHelper.CurrentConfiguration: once it exists, the tools have read
            // (and saved) the file, in their own order.
            await serviceProvider.GetServiceAsync(typeof(IDevelopmentConfigurationService));
            return ConfigurationHelper.CurrentConfiguration;
        }

        private static bool SamePath(string a, string b)
        {
            return string.Equals((a ?? string.Empty).Trim().TrimEnd('\\'), (b ?? string.Empty).Trim().TrimEnd('\\'),
                                 StringComparison.OrdinalIgnoreCase);
        }
    }
}
