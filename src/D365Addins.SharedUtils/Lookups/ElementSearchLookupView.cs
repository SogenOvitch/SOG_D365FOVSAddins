using System.ComponentModel;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Element lookup: a search box over a grid of Name / Model. Built the way WizardKit's table and data type lookups are,
    /// from its <see cref="SearchLookupView{TQuery, TResult}"/>.
    /// </summary>
    [DesignerCategory("Code")]
    public class ElementSearchLookupView : SearchLookupView<SearchQuery, ElementSearchResult>
    {
        /// <param name="detailCaption">Header of the second column.</param>
        public ElementSearchLookupView(string detailCaption)
        {
            SetDesignSize(new System.Drawing.Size(520, 330));
            InitGrid(
                new SearchColumn("Name", nameof(ElementSearchResult.Name)),
                new SearchColumn(detailCaption, nameof(ElementSearchResult.Detail), 180));
        }

        protected override string ValueOf(ElementSearchResult result)
        {
            return result == null ? string.Empty : result.Name;
        }
    }
}
