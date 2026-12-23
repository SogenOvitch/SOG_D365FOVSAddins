using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The search behind a base enum lookup: the base enums of every model and of the kernel (NoYes is a kernel one),
    /// with the model each comes from. Hand it to an <see cref="EnumLookupProvider"/>.
    ///
    /// <para>The search box takes what Application Explorer's takes (<see cref="MetadataFilter"/>): a part of the
    /// name, a regular expression, or a filter such as model:"Application Suite".</para>
    /// </summary>
    public sealed class EnumSearchEngine : ISearchEngine<SearchQuery, EnumSearchResult>
    {
        /// <summary>Above this many matches the search is refused: nobody picks an enum out of that many rows.</summary>
        public const int MaxResults = 5000;

        /// <summary>What the Model column shows for a kernel enum: Application Explorer lists them under System Documentation.</summary>
        public const string KernelModel = "System";

        public Task<IReadOnlyList<EnumSearchResult>> SearchAsync(SearchQuery query)
        {
            string text = query == null || query.Text == null ? string.Empty : query.Text.Trim();
            return Task.Run(() => Search(text));
        }

        private static IReadOnlyList<EnumSearchResult> Search(string text)
        {
            if (text.Length == 0)
            {
                throw new InvalidOperationException("Enter a name, or a part of one, to find.");
            }

            IReadOnlyList<MetadataSearchResult> enums = MetadataSearch.Search(text, typeof(AxEnum));
            if (enums.Count > MaxResults)
            {
                throw new InvalidOperationException("More than " + MaxResults.ToString("N0") + " base enums match. Make the filter more specific.");
            }

            return enums.Select(element => new EnumSearchResult(element.Name, ModelOf(element))).ToList();
        }

        private static string ModelOf(MetadataSearchResult element)
        {
            if (element.IsKernel || element.Models == null)
            {
                return KernelModel;
            }
            return string.Join(", ", element.Models.Select(model => model.DisplayName));
        }
    }
}
