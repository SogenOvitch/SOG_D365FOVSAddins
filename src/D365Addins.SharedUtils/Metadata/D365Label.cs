using Microsoft.Dynamics.Framework.Tools.Labels;

namespace D365Addins.SharedUtils
{
    public class D365Label
    {
        public string LabelId { get; set; }
        public string LabelText { get; set; }
        public string LabelComment { get; set; }

        public LabelState State { get; set; }

        public D365Label(string labelId, string labelText, string labelComment, LabelState state = LabelState.Insert)
        {
            LabelId = labelId;
            LabelText = labelText;
            LabelComment = labelComment;
            State = state;
        }
    }
}
