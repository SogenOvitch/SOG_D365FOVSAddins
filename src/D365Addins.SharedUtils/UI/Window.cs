namespace D365Addins.SharedUtils
{
    public class Window : System.Windows.Window
    {
        public ControlState State { get; set; }

        public Window(string title)
        {
            Title = title;
        }
    }
}
