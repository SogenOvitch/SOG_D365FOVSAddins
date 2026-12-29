using System.ComponentModel;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Base enum lookup: a search box over a grid of Enum Name / Model. Built the way WizardKit's table and data type
    /// lookups are, from its <see cref="SearchLookupView{TQuery, TResult}"/>.
    /// </summary>
    [DesignerCategory("Code")]
    public class EnumSearchLookupView : SearchLookupView<SearchQuery, EnumSearchResult>
    {
        public EnumSearchLookupView()
        {
            SetDesignSize(new System.Drawing.Size(520, 330));
            InitGrid(
                new SearchColumn("Enum Name", "EnumName"),
                new SearchColumn("Model", "Model", 180));
        }

        protected override string ValueOf(EnumSearchResult result)
        {
            return result == null ? string.Empty : result.EnumName;
        }
    }
}
