using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

using System;
using System.Collections.Generic;
using System.ComponentModel.Design;

namespace D365Addins.Vsix
{
    /// <summary>
    /// The entries of a menu that lists add-ins, one each: a DynamicItemStart button of the .vsct stands for all of them.
    /// </summary>
    internal sealed class AddinCommands
    {
        private readonly AsyncPackage package;
        private readonly Func<IList<string>> readCaptions;
        private readonly Action<int> start;
        private readonly Predicate<int> isShown;

        private IList<string> captions;
        private int firstCommandId;

        /// <param name="readCaptions">The menu texts of the add-ins. The position in this list identifies the add-in.</param>
        /// <param name="start">Starts the add-in of a given position.</param>
        /// <param name="isShown">
        /// Whether the add-in of a given position is in the menu this time. Without it they all are, and the text of the .vsct
        /// is shown, greyed out, when there is none.
        /// </param>
        public AddinCommands(AsyncPackage package, Func<IList<string>> readCaptions, Action<int> start, Predicate<int> isShown = null)
        {
            this.package = package;
            this.readCaptions = readCaptions;
            this.start = start;
            this.isShown = isShown;
        }

        /// <param name="first">The button of the .vsct. The add-ins take its id and the next ones.</param>
        public void AddTo(OleMenuCommandService commandService, CommandID first)
        {
            firstCommandId = first.ID;
            commandService.AddCommand(new DynamicItemMenuCommand(first, IsAddinCommand, OnStart, OnQuery));
        }

        private bool IsAddinCommand(int commandId)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            int index = commandId - firstCommandId;
            // The first id always belongs to the list: it is the placeholder when there is no add-in. In a menu that is not
            // the add-ins' own, the add-ins are not even looked for before one may be shown.
            return index == 0 || (index > 0 && (isShown == null || isShown(index)) && index < Captions.Count);
        }

        private void OnQuery(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            var command = (DynamicItemMenuCommand)sender;
            int index = IndexOf(command);
            bool isOffered = isShown == null || isShown(index);

            if (isOffered && index < Captions.Count)
            {
                command.Text = Captions[index];
                command.Visible = true;
                command.Enabled = true;
            }
            else
            {
                command.Visible = isShown == null && index == 0;
                command.Enabled = false;
            }

            // The match belongs to this query only.
            command.MatchedCommandId = 0;
        }

        private void OnStart(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            int index = IndexOf((DynamicItemMenuCommand)sender);
            if (index >= Captions.Count)
            {
                return;
            }

            try
            {
                OutputLog.Write("Starting " + Captions[index] + ".");
                start(index);
            }
            catch (Exception ex)
            {
                OutputLog.WriteOnce("Starting " + Captions[index] + " failed", ex);
                ShowError(ex);
            }
        }

        private int IndexOf(DynamicItemMenuCommand command)
        {
            int commandId = command.MatchedCommandId == 0 ? firstCommandId : command.MatchedCommandId;
            return commandId - firstCommandId;
        }

        /// <summary>The menu texts of the add-ins; empty when the add-in assembly cannot be used here.</summary>
        private IList<string> Captions
        {
            get
            {
                ThreadHelper.ThrowIfNotOnUIThread();

                if (captions == null)
                {
                    try
                    {
                        captions = readCaptions();
                        OutputLog.Write("Add-ins found: " + (captions.Count == 0 ? "none" : string.Join(", ", captions)) + ".");
                    }
                    catch (Exception ex)
                    {
                        // Typically the Finance and Operations tools are not installed: nothing to offer.
                        OutputLog.WriteOnce("Listing the add-ins failed", ex);
                        captions = new List<string>();
                    }
                }
                return captions;
            }
        }

        private void ShowError(Exception ex)
        {
            VsShellUtilities.ShowMessageBox(
                package,
                ex.Message,
                AddinResources.BrandMenuCaption,
                OLEMSGICON.OLEMSGICON_WARNING,
                OLEMSGBUTTON.OLEMSGBUTTON_OK,
                OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
        }
    }
}
