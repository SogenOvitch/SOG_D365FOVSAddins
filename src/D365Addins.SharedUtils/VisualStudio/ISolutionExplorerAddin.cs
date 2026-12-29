namespace D365Addins.SharedUtils
{
    /// <summary>
    /// For a main-menu add-in that wants another caption, or a fixed place, in Solution Explorer's submenu. The others
    /// keep their caption, and come after in alphabetical order.
    /// </summary>
    public interface ISolutionExplorerAddin
    {
        string SolutionExplorerCaption { get; }

        /// <summary>Lowest first.</summary>
        int SolutionExplorerOrder { get; }
    }
}
