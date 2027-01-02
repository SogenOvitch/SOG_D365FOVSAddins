using D365Addins.SharedUtils;

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

using IAsyncServiceProvider = Microsoft.VisualStudio.Shell.IAsyncServiceProvider;

namespace D365Addins.Vsix
{
    /// <summary>
    /// The only place that touches D365Addins. That assembly needs the Finance and Operations tools; when they
    /// are missing, loading it fails. Keeping each call in its own non-inlined method makes the failure surface
    /// here, as an exception the caller can catch, instead of in whichever method happened to be compiled first.
    /// </summary>
    internal static class AddinBridge
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static IList<string> Captions()
        {
            return SolutionExplorerAddins.Captions;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool CanStartOn(object hierarchy, uint itemId)
        {
            return SolutionExplorerAddins.CanStartOn(hierarchy, itemId);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Start(int index, object hierarchy, uint itemId)
        {
            SolutionExplorerAddins.Start(index, hierarchy, itemId);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static IList<string> CodeEditorCaptions()
        {
            return CodeEditorAddins.Captions;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool CanStartOnCode(int index, string path)
        {
            return CodeEditorAddins.CanStartOn(index, path);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void StartFromCode(int index)
        {
            CodeEditorAddins.Start(index);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static Task<IList<string>> ConfigurationAddinPathsAsync(IAsyncServiceProvider serviceProvider)
        {
            return ConfigurationAddinPaths.GetAsync(serviceProvider);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static Task<bool> UpdateConfigurationAddinPathsAsync(IAsyncServiceProvider serviceProvider, string previous, string wanted)
        {
            return ConfigurationAddinPaths.UpdateAsync(serviceProvider, previous, wanted);
        }
    }
}
