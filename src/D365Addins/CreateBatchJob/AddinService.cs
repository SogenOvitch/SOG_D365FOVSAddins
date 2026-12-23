using D365Addins.SharedUtils;

using System.Windows.Forms;

namespace D365Addins.CreateBatchJob
{
    public class AddinService
    {
        public static void Launch(Microsoft.Dynamics.Framework.Tools.Extensibility.AddinDesignerEventArgs designerEventArgs = null)
        {
            MetaModelUtils.InitFromDesigner(designerEventArgs);
            MetaModelUtils.CheckThrowAllowedProjects();

            var forceClose = false;
            var form = new Form
            {
                Text = AddinResources.CreateBatchJob + " Dialog",
                Size = new System.Drawing.Size(900, 700),
                StartPosition = FormStartPosition.CenterScreen
            };

            form.FormClosing += (s, e) =>
            {
                if (forceClose == false && MessageBox.Show("Close wizard ?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.No)
                {
                    e.Cancel = true;
                }
            };

            var wizard = new SetupWizard { Dock = DockStyle.Fill };

            wizard.Finished += (s, e) =>
            {
                forceClose = true;
                form.Close();
            };
            wizard.Cancelled += (s, e) =>
            {
                if (MessageBox.Show("Cancel wizard ?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    forceClose = true;
                    form.Close();
                }
            };

            form.Controls.Add(wizard);
            wizard.Start();
            wizard.FitWindow(form);
            form.ShowDialog();
        }
    }
}
