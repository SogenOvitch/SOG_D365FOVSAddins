using D365Addins.SharedUtils;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace D365Addins.AutoFillPatternDesign
{
    public class PatternPickerSkipDialog : OkCancelSkipWindow
    {
        public string SelectedPattern { get; private set; }
        public bool AddOptional { get; private set; }

        public PatternPickerSkipDialog(IEnumerable<string> options, string defaultValue = null, bool isChecked = false, string forTarget = "form design") : base(AddinResources.AutoFillPatternDesign + " Dialog")
        {
            var combo = new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 8),
                ItemsSource = options,
                SelectedIndex = defaultValue == null ? -1 : options.ToList().IndexOf(defaultValue)
            };
            AddWithLabel($"Select a pattern for {forTarget}:", combo);

            var checkBox = new CheckBox
            {
                Margin = new Thickness(0, 0, 0, 8),
                IsChecked = isChecked,
            };
            AddWithLabel("Add optional controls ?", checkBox);

            var hyperlinkBlock = new TextBlock
            {
                Margin = new Thickness(0, 0, 0, 8)
            };
            hyperlinkBlock.Inlines.Add(ControlUtils.GetHyperlink("Don't forget to follow best practices here",
                "https://learn.microsoft.com/en-us/dynamics365/fin-ops-core/dev-itpro/user-interface/select-form-pattern#list-of-classes-of-top-level-form-patterns"));

            Stack.Children.Add(hyperlinkBlock);

            OkAction = () =>
            {
                SelectedPattern = combo.SelectedItem == null ? null : (combo.SelectedItem as string);
                AddOptional = checkBox.IsChecked ?? false;
            };
            DialogResultFunc = () => combo.SelectedItem != null;
        }
    }
}
