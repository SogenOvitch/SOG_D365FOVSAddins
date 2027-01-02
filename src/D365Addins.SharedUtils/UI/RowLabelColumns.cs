using System;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The columns of a grid of <see cref="ILabelledRow"/> that fill in the label of each row: its ID, with the label
    /// lookup, and its text in each language of the label file. The texts of a label that exists are only shown.
    /// </summary>
    public sealed class RowLabelColumns
    {
        private readonly WizardDataGridView grid;
        private readonly RowLabelSource source;
        private DataGridViewColumn[] texts = new DataGridViewColumn[0];

        /// <param name="grid">Bound to its rows, or about to be: the label columns are not.</param>
        public RowLabelColumns(WizardDataGridView grid, RowLabelSource source)
        {
            this.grid = grid;
            this.source = source;

            // Columns bound to nothing get and give their values through the events below.
            grid.VirtualMode = true;
            grid.CellValueNeeded += OnValueNeeded;
            grid.CellValuePushed += OnValuePushed;
            grid.CellBeginEdit += (s, e) => e.Cancel |= IsText(e.ColumnIndex) && IsShownOnly(e.RowIndex);
            grid.CellFormatting += (s, e) =>
            {
                if (IsText(e.ColumnIndex) && IsShownOnly(e.RowIndex)) e.CellStyle.ForeColor = WizardTheme.HintForeColor;
            };

            IdColumn = new DataGridViewTextBoxColumn
            {
                Name = "LabelId",
                HeaderText = "Label ID",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            };
        }

        /// <summary>Add it where it belongs: the texts go after the last column.</summary>
        public DataGridViewTextBoxColumn IdColumn { get; }

        /// <summary>Shows a column per language of the label file, and looks every label up again.</summary>
        public void Use(D365Project project, D365LabelFile labelFile)
        {
            source.Use(project, labelFile);

            if (!texts.Select(x => x.HeaderText).SequenceEqual(source.Languages.Select(HeaderOf)))
            {
                foreach (DataGridViewColumn column in texts) grid.Columns.Remove(column);

                texts = source.Languages.Select(language => (DataGridViewColumn)new DataGridViewTextBoxColumn
                {
                    Name = "LabelText_" + language,
                    HeaderText = HeaderOf(language),
                    Tag = language,
                    AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                }).ToArray();
                grid.Columns.AddRange(texts);
            }

            foreach (DataGridViewRow row in grid.Rows) LabelAt(row.Index)?.Refresh();
            grid.Invalidate();
        }

        private static string HeaderOf(string language)
        {
            return "Label text (" + language + ")";
        }

        private void OnValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            RowLabel label = LabelAt(e.RowIndex);
            if (label == null) return;

            if (e.ColumnIndex == IdColumn.Index) e.Value = label.Id;
            else if (IsText(e.ColumnIndex)) e.Value = label.TextIn((string)grid.Columns[e.ColumnIndex].Tag);
        }

        private void OnValuePushed(object sender, DataGridViewCellValueEventArgs e)
        {
            RowLabel label = LabelAt(e.RowIndex);
            if (label == null) return;

            if (e.ColumnIndex == IdColumn.Index) label.Id = e.Value as string;
            else if (IsText(e.ColumnIndex)) label.SetText((string)grid.Columns[e.ColumnIndex].Tag, e.Value as string);

            grid.InvalidateRow(e.RowIndex); // the one changes the others
        }

        private bool IsText(int columnIndex)
        {
            return columnIndex >= 0 && Array.IndexOf(texts, grid.Columns[columnIndex]) >= 0;
        }

        /// <summary>Whether the texts are those of a label that exists.</summary>
        private bool IsShownOnly(int rowIndex)
        {
            RowLabel label = LabelAt(rowIndex);
            return label != null && label.Id.Length > 0 && !label.IsNew;
        }

        private RowLabel LabelAt(int rowIndex)
        {
            return rowIndex < 0 || rowIndex >= grid.Rows.Count ? null : (grid.Rows[rowIndex].DataBoundItem as ILabelledRow)?.Label;
        }
    }
}
