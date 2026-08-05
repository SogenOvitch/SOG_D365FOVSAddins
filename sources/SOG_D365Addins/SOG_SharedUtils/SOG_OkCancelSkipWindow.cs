using System.Windows;
using System.Windows.Controls;

namespace SOG_SharedUtils
{
    public class SOG_OkCancelSkipWindow : SOG_OkCancelWindow
    {
        protected Button skipButton;

        public SOG_OkCancelSkipWindow(string title) : base(title)
        {
            skipButton = WindowUtils.GetButton("Skip", () => {
                State = SOG_WindowState.Skip;
                DialogResult = null;
                Close();
            });
            skipButton.Margin = new Thickness(8, 0, 0, 0);

            btnRow.Children.Add(skipButton);
        }
    }
}
