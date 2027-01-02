using Microsoft.VisualStudio;
using Microsoft.VisualStudio.TextManager.Interop;

namespace D365Addins.SharedUtils
{
    /// <summary>The text of the code editor that is active in Visual Studio, unsaved changes included, and where its caret is.</summary>
    public sealed class CodeEditorText
    {
        private CodeEditorText(string text, int caret)
        {
            Text = text;
            Caret = caret;
        }

        public string Text { get; }

        /// <summary>In characters from the start of <see cref="Text"/>. A right-click puts it where it is made.</summary>
        public int Caret { get; }

        /// <summary>Null when no code editor is active.</summary>
        public static CodeEditorText Active()
        {
            var manager = MetaModelUtils.ServiceProvider?.GetService(typeof(SVsTextManager)) as IVsTextManager;
            if (manager == null || ErrorHandler.Failed(manager.GetActiveView(0, null, out IVsTextView view)) || view == null) return null;

            if (ErrorHandler.Failed(view.GetBuffer(out IVsTextLines lines)) ||
                ErrorHandler.Failed(lines.GetLastLineIndex(out int lastLine, out int lastColumn)) ||
                ErrorHandler.Failed(lines.GetLineText(0, 0, lastLine, lastColumn, out string text)) ||
                ErrorHandler.Failed(view.GetCaretPos(out int line, out int column)) ||
                ErrorHandler.Failed(lines.GetPositionOfLineIndex(line, column, out int caret))) return null;

            return new CodeEditorText(text, caret);
        }
    }
}
