using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The search behind a query lookup: the queries of every model, with the model each comes from. Hand it to a
    /// <see cref="QueryLookupProvider"/>.
    ///
    /// <para>The search box takes what Application Explorer's takes (<see cref="MetadataFilter"/>): a part of the
    /// name, a regular expression, or a filter such as model:"Application Suite".</para>
    /// </summary>
    public sealed class QuerySearchEngine : ISearchEngine<SearchQuery, QuerySearchResult>
    {
        /// <summary>Above this many matches the search is refused: nobody picks a query out of that many rows.</summary>
        public const int MaxResults = 5000;

        public Task<IReadOnlyList<QuerySearchResult>> SearchAsync(SearchQuery query)
        {
            string text = query == null || query.Text == null ? string.Empty : query.Text.Trim();
            return Task.Run(() => Search(text));
        }

        private static IReadOnlyList<QuerySearchResult> Search(string text)
        {
            if (text.Length == 0)
            {
                throw new InvalidOperationException("Enter a name, or a part of one, to find.");
            }

            IReadOnlyList<MetadataSearchResult> queries = MetadataSearch.Search(text, typeof(AxQuery));
            if (queries.Count > MaxResults)
            {
                throw new InvalidOperationException("More than " + MaxResults.ToString("N0") + " queries match. Make the filter more specific.");
            }

            return queries.Select(element => new QuerySearchResult(element.Name,
                string.Join(", ", element.Models.Select(model => model.DisplayName)))).ToList();
        }

        /// <summary>What is wrong with the query typed, or null: for <see cref="DataProviderPage.QueryCheck"/>.</summary>
        public static string Check(string name)
        {
            return MetadataSearch.Exists(name, typeof(AxQuery)) ? null : "Query \"" + name.Trim() + "\" does not exist.";
        }
    }
}
