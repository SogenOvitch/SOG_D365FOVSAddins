using System.Windows;
using System.Windows.Controls;

namespace D365Addins.SharedUtils
{
    public class OkCancelSkipWindow : OkCancelWindow
    {
        protected Button skipButton;

        public OkCancelSkipWindow(string title) : base(title)
        {
            skipButton = ControlUtils.GetButton("Skip", () => {
                State = ControlState.Skip;
                DialogResult = null;
                Close();
            });
            skipButton.Margin = new Thickness(8, 0, 0, 0);

            btnRow.Children.Add(skipButton);
        }
    }
}
