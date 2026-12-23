using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

using System;
using System.Collections.Generic;

namespace D365Addins.Vsix
{
    /// <summary>
    /// The Output window pane named after BrandMenuCaption (Branding.props): what the package did at start-up, and
    /// every error it would otherwise have to swallow to keep a context menu working (a menu cannot show an error box
    /// on each right-click).
    /// </summary>
    internal static class OutputLog
    {
        private static readonly Guid PaneId = new Guid("3faa575b-ac65-45d7-a727-107b66b225b9");
        private static readonly HashSet<string> reported = new HashSet<string>();
        private static IVsOutputWindowPane pane;

        public static void Write(string message)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (pane == null)
            {
                var outputWindow = Package.GetGlobalService(typeof(SVsOutputWindow)) as IVsOutputWindow;
                if (outputWindow == null)
                {
                    return;
                }

                Guid id = PaneId;
                outputWindow.CreatePane(ref id, AddinResources.BrandMenuCaption, 1, 0);
                outputWindow.GetPane(ref id, out pane);
                if (pane == null)
                {
                    return;
                }
            }

            pane.OutputStringThreadSafe(DateTime.Now.ToString("HH:mm:ss") + "  " + message + Environment.NewLine);
        }

        private static string lastDecision;

        /// <summary>Writes a message only when it differs from the previous one passed here: menus are queried constantly.</summary>
        public static void WriteWhenChanged(string message)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (message != lastDecision)
            {
                lastDecision = message;
                Write(message);
            }
        }

        /// <summary>Writes an error the first time it happens only: query handlers run on every right-click.</summary>
        public static void WriteOnce(string context, Exception ex)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            string text = context + ": " + ex;
            if (reported.Add(text))
            {
                Write(text);
            }
        }
    }
}
