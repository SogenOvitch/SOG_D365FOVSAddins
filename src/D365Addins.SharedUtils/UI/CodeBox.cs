using System.Drawing;
using System.Windows.Forms;

using WizardKit;

namespace D365Addins.SharedUtils
{
    /// <summary>A box that shows code on a wizard page, to read or to copy.</summary>
    public static class CodeBox
    {
        /// <summary>Add it to a page as a row that fills what is left.</summary>
        public static TextBox Create()
        {
            return new Box
            {
                Multiline = true,
                ReadOnly = true,
                WordWrap = false,
                ScrollBars = ScrollBars.Both,
                Dock = DockStyle.Fill,
                Font = new Font("Consolas", 9f),
                BackColor = WizardTheme.ContentBackColor,
            };
        }

        /// <summary>A text box asks for the height of its whole text: the page would scroll instead of the box.</summary>
        private sealed class Box : TextBox
        {
            public override Size GetPreferredSize(Size proposedSize)
            {
                return new Size(base.GetPreferredSize(proposedSize).Width, Font.Height * 5);
            }
        }
    }
}
