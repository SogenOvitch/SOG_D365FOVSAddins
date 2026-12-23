using System;
using System.Threading.Tasks;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>Attach an <see cref="EnumSearchLookupView"/> to a field or column.</summary>
    public class EnumLookupProvider : ILookupProvider<string>
    {
        private readonly ISearchEngine<SearchQuery, EnumSearchResult> _engine;

        public EnumLookupProvider(ISearchEngine<SearchQuery, EnumSearchResult> engine)
        {
            if (engine == null) throw new ArgumentNullException("engine");
            _engine = engine;
        }

        public Task<LookupResult<string>> LookupAsync(ILookupHost host, string currentValue)
        {
            var view = new EnumSearchLookupView { Engine = _engine };
            return host.ShowAsync(view);
        }
    }
}
