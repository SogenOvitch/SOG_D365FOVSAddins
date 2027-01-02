using System;
using System.Threading.Tasks;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>Attach an <see cref="ElementSearchLookupView"/> to a field or column.</summary>
    public class ElementLookupProvider : ILookupProvider<string>
    {
        private readonly ISearchEngine<SearchQuery, ElementSearchResult> _engine;
        private readonly Func<string> _detailCaption;

        public ElementLookupProvider(ISearchEngine<SearchQuery, ElementSearchResult> engine)
            : this(engine, () => "Model")
        {
        }

        /// <param name="detailCaption">Header of the second column, asked each time the lookup opens.</param>
        public ElementLookupProvider(ISearchEngine<SearchQuery, ElementSearchResult> engine, Func<string> detailCaption)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _detailCaption = detailCaption;
        }

        public Task<LookupResult<string>> LookupAsync(ILookupHost host, string currentValue)
        {
            return host.ShowAsync(new ElementSearchLookupView(_detailCaption()) { Engine = _engine });
        }
    }
}
