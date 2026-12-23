using D365Addins.SharedUtils;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace D365Addins.AutoFillPatternDesign
{
    public class PatternPickerDialog : OkCancelWindow
    {
        public string SelectedPattern { get; private set; }
        public bool AddOptional { get; private set; }
        /// <summary>What the user left in the prefix box; null when it was not shown.</summary>
        public string NamePrefix { get; private set; }

        /// <param name="namePrefix">When not null, a box to change the prefix of the new control names, filled with it.</param>
        public PatternPickerDialog(IEnumerable<string> options, string defaultValue = null, bool isChecked = false, string forTarget = "form design",
                                   string namePrefix = null) : base(AddinResources.AutoFillPatternDesign + " Dialog")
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

            TextBox prefixBox = null;
            if (namePrefix != null)
            {
                prefixBox = new TextBox
                {
                    Margin = new Thickness(0, 0, 0, 8),
                    Text = namePrefix,
                };
                AddWithLabel("Prefix of the new control names (form extension):", prefixBox);
            }

            Stack.Children.Add(new TextBlock
            {
                Text = "IMPORTANT : IT WILL CLEAR ALL THE CONTROLS OF THE " + forTarget.ToUpperInvariant() +
                    "\nUNSAVED CHANGES ARE SAVED FIRST; THE DESIGNER IS THEN RELOADED, WITHOUT UNDO HISTORY",
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4)
            });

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
                NamePrefix = prefixBox?.Text.Trim();
            };
            DialogResultFunc = () =>
            {
                if (combo.SelectedItem == null) return false;

                // Part of control names: an X++ identifier, or nothing.
                if (!string.IsNullOrEmpty(NamePrefix) && !Regex.IsMatch(NamePrefix, "^[A-Za-z_][A-Za-z0-9_]*$"))
                {
                    MessageBox.Show(this, "The prefix may hold letters, digits and underscores, and starts with a letter or an underscore.",
                        Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                return true;
            };
        }
    }
}
