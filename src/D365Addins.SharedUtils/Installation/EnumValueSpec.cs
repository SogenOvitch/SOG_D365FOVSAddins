namespace D365Addins.SharedUtils
{
    /// <summary>A value an enum is to have: a new one, or what becomes of one it has.</summary>
    public sealed class EnumValueSpec
    {
        /// <param name="previousName">The name of the value it has, or null for a new one.</param>
        /// <param name="label">A label reference, or empty for none.</param>
        /// <param name="value">The integer; null to keep that of a value it has, and to number a new one after the others.</param>
        public EnumValueSpec(string previousName, string name, string label, int? value)
        {
            PreviousName = previousName;
            Name = name;
            Label = label ?? string.Empty;
            Value = value;
        }

        public string PreviousName { get; }

        public string Name { get; }

        public string Label { get; }

        public int? Value { get; }
    }
}
