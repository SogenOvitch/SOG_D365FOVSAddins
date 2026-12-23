using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Commands;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;

using System;
using System.Collections.Generic;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The designer's own context-menu commands, run through an automation object (<see cref="ICommandProvider"/>), so
    /// they do what a click does: one undo step each, on Visual Studio's main thread.
    /// </summary>
    public static class DesignerCommands
    {
        /// <summary>Whether the node's context menu has New for that kind of element (or New After, where it exists).</summary>
        /// <param name="domainClassId">The designer's id of the element, such as <c>FieldString.DomainClassId</c>.</param>
        public static bool CanAdd(object node, Guid domainClassId)
        {
            var commandProvider = node as ICommandProvider;
            if (commandProvider == null) return false;

            try
            {
                return commandProvider.CanExecuteAdd(domainClassId);
            }
            catch (InvalidOperationException)
            {
                // "Command Add does not exist on the element": the node has no such New.
                return false;
            }
        }

        /// <summary>
        /// Moves an element up among its siblings until it comes right after another one, by the designer's Move Up:
        /// one undo step per move. Stops where it cannot move further, or if it already is at or above that place.
        /// </summary>
        /// <param name="siblings">The names under the container, in the designer's order; read again after each move.</param>
        public static void MoveAfter(object element, string elementName, string afterName, Func<IList<string>> siblings)
        {
            var commandProvider = element as ICommandProvider;
            if (commandProvider == null || elementName == null || afterName == null) return;

            var names = siblings();
            int index = IndexOf(names, elementName);

            // Each move takes it one place up: never more moves than places.
            for (int moves = names.Count; moves > 0; moves--)
            {
                int afterIndex = IndexOf(names, afterName);

                if (index < 0 || afterIndex < 0 || index <= afterIndex + 1 || CanExecute(commandProvider, CommandType.MoveUp) == false)
                {
                    return;
                }

                commandProvider.Execute(CommandType.MoveUp);

                // Stops unless it did go up one place, not to move blindly.
                names = siblings();
                int moved = IndexOf(names, elementName);
                if (moved != index - 1) return;
                index = moved;
            }
        }

        private static bool CanExecute(ICommandProvider commandProvider, CommandType commandType)
        {
            try
            {
                return commandProvider.CanExecute(commandType);
            }
            catch (InvalidOperationException)
            {
                // "Command ... does not exist on the element".
                return false;
            }
        }

        private static int IndexOf(IList<string> names, string name)
        {
            for (int i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], name, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }
    }
}
