namespace D365Addins.SharedUtils
{
    /// <summary>One row of an element lookup: a name, and something that tells it from the others, such as its model.</summary>
    public class ElementSearchResult
    {
        public ElementSearchResult() { }

        public ElementSearchResult(string name, string detail)
        {
            Name = name;
            Detail = detail;
        }

        public string Name { get; set; }
        public string Detail { get; set; }
    }
}
