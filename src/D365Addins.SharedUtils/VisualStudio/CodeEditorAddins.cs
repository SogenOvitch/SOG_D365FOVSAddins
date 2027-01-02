using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The door VSIX uses to offer add-ins on the right-click menu of the X++ editor: those that implement
    /// <see cref="ICodeEditorAddin"/>. As <see cref="SolutionExplorerAddins"/>, it uses plain types only.
    /// </summary>
    public static class CodeEditorAddins
    {
        private static List<ICodeEditorAddin> addins;

        private static List<ICodeEditorAddin> Addins => addins ?? (addins = typeof(CodeEditorAddins).Assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && typeof(ICodeEditorAddin).IsAssignableFrom(type))
            .Select(type => (ICodeEditorAddin)Activator.CreateInstance(type))
            .OrderBy(addin => addin.Caption, StringComparer.CurrentCultureIgnoreCase)
            .ToList());

        /// <summary>Menu texts of the add-ins, in menu order. The position in this list identifies the add-in.</summary>
        public static IList<string> Captions => Addins.Select(x => x.Caption).ToList();

        /// <param name="path">The file of the editor.</param>
        public static bool CanStartOn(int index, string path)
        {
            return index >= 0 && index < Addins.Count && Addins[index].CanStartOn(path);
        }

        public static void Start(int index)
        {
            Addins[index].Start();
        }
    }
}
