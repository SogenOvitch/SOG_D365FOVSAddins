using System.Windows.Forms;

using WizardKit;

namespace D365Addins.CreateOrExtendMethods
{
    /// <summary>The columns of the lists of methods to tick.</summary>
    internal static class MethodColumns
    {
        public static DataGridViewColumn Tick(string property, WizardScale scale)
        {
            var column = new DataGridViewCheckBoxColumn
            {
                Name = property,
                HeaderText = "Add",
                DataPropertyName = property,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            };
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            scale.SetWidth(column, 50);
            return column;
        }

        /// <param name="width">In design pixels; 0 for what is left.</param>
        public static DataGridViewColumn Text(string property, string caption, WizardScale scale, int width = 0)
        {
            var column = new DataGridViewTextBoxColumn
            {
                Name = property,
                HeaderText = caption,
                DataPropertyName = property,
                AutoSizeMode = width == 0 ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None,
                ReadOnly = true,
            };
            if (width > 0) scale.SetWidth(column, width);
            return column;
        }
    }
}
