namespace D365Addins.SharedUtils
{
    /// <summary>One row of the base enum search results.</summary>
    public class EnumSearchResult
    {
        public EnumSearchResult() { }

        public EnumSearchResult(string enumName, string model)
        {
            EnumName = enumName;
            Model = model;
        }

        public string EnumName { get; set; }
        public string Model { get; set; }
    }
}
