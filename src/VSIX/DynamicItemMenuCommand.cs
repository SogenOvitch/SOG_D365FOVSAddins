using Microsoft.VisualStudio.Shell;

using System;
using System.ComponentModel.Design;

namespace D365Addins.Vsix
{
    /// <summary>
    /// One command object standing for a whole run of menu entries (a DynamicItemStart button in the .vsct).
    /// Visual Studio asks whether an id belongs to the run; the id it matched is then available to the handlers.
    /// </summary>
    internal sealed class DynamicItemMenuCommand : OleMenuCommand
    {
        private readonly Predicate<int> isPartOfRun;

        public DynamicItemMenuCommand(CommandID firstId, Predicate<int> isPartOfRun, EventHandler invoke, EventHandler beforeQueryStatus)
            : base(invoke, null, beforeQueryStatus, firstId)
        {
            this.isPartOfRun = isPartOfRun;
        }

        public override bool DynamicItemMatch(int cmdId)
        {
            if (isPartOfRun(cmdId))
            {
                MatchedCommandId = cmdId;
                return true;
            }

            MatchedCommandId = 0;
            return false;
        }
    }
}
