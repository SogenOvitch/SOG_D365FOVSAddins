using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Patterns;

namespace D365Addins.AutoFillPatternDesign
{
    /// <summary>The node a control is in the pattern of one of its containers: see <see cref="FormService.PartOf"/>.</summary>
    public sealed class PatternPart
    {
        public PatternPart(IPatternable owner, Pattern pattern, PatternNode node)
        {
            Owner = owner;
            Pattern = pattern;
            Node = node;
        }

        /// <summary>The container whose pattern it is: a control, or the Design.</summary>
        public IPatternable Owner { get; }

        public Pattern Pattern { get; }

        public PatternNode Node { get; }

        /// <summary>The part, for a user to read: its friendly name, else its control type.</summary>
        public string DisplayName => string.IsNullOrEmpty(Node.FriendlyName) ? Node.Type : Node.FriendlyName;
    }
}
