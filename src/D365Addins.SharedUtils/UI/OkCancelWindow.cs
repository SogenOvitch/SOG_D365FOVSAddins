using System;
using System.Windows;
using System.Windows.Controls;

namespace D365Addins.SharedUtils
{
    public class OkCancelWindow : Window
    {
        public Action OkAction { get; set; }
        public Action CancelAction { get; set; }
        public Func<bool?> DialogResultFunc { get; set; }

        public StackPanel Stack { get; private set; }

        public new object Content { get; private set; }

        protected StackPanel btnRow;
        protected Button okButton;
        protected Button cancelButton;

        public OkCancelWindow(string title) : base(title)
        {
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            // Set VS main window as owner so dialog stays on top
            Owner = Application.Current.MainWindow;

            var contentStack = new StackPanel
            {
                Margin = new Thickness(20),
            };

            Stack = new StackPanel();

            contentStack.Children.Add(Stack);

            btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            okButton = ControlUtils.GetButton("Ok", OkActionMethod);
            okButton.IsDefault = true;
            okButton.Margin = new Thickness(0, 0, 8, 0);

            btnRow.Children.Add(okButton);

            cancelButton = ControlUtils.GetButton("Cancel", CancelActionMethod);
            cancelButton.IsCancel = true;

            btnRow.Children.Add(cancelButton);

            contentStack.Children.Add(btnRow);

            Content = contentStack;
            base.Content = Content;
        }

        protected void OkActionMethod()
        {
            OkAction?.Invoke();
            var dialogResult = DialogResultMethod();
            if (dialogResult == true || dialogResult == null)
            {
                State = ControlState.Ok;
                DialogResult = dialogResult;
                Close();
            }
            else
            {
                DialogResult = null;
            }
        }

        protected void CancelActionMethod()
        {
            CancelAction?.Invoke();
            State = ControlState.Cancel;
            DialogResult = false;
            Close();
        }

        protected bool? DialogResultMethod()
        {
            return DialogResultFunc?.Invoke();
        }

        public virtual void AddWithLabel(UIElementCollection collection, string label, UIElement element)
        {
            ControlUtils.AddWithLabel(collection, label, element);

            element.TextInput += (s, e) => {
                okButton.IsEnabled = DialogResultMethod() ?? true;
            };
            element.KeyUp += (s, e) => {
                okButton.IsEnabled = DialogResultMethod() ?? true;
            };
            element.LostFocus += (s, e) => {
                okButton.IsEnabled = DialogResultMethod() ?? true;
            };

            if (element is ItemsControl itemsElement)
            {
                itemsElement.Items.CurrentChanged += (s, e) => {
                    okButton.IsEnabled = DialogResultMethod() ?? true;
                };
            }

            okButton.IsEnabled = DialogResultMethod() ?? true;
        }

        public virtual void AddWithLabel(string label, UIElement element)
        {
            AddWithLabel(Stack.Children, label, element);
        }

        public new virtual bool? ShowDialog()
        {
            okButton.IsEnabled = DialogResultMethod() ?? true;

            return base.ShowDialog();
        }
    }
}
