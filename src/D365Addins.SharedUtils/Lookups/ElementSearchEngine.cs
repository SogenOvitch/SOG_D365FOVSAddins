using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The search behind the lookup of an element of one type: those of every model and of the kernel, with the model each
    /// comes from. Hand it to an <see cref="ElementLookupProvider"/>.
    ///
    /// <para>The search box takes what Application Explorer's takes (<see cref="MetadataFilter"/>): a part of the
    /// name, a regular expression, or a filter such as model:"Application Suite".</para>
    /// </summary>
    public sealed class ElementSearchEngine : ISearchEngine<SearchQuery, ElementSearchResult>
    {
        /// <summary>Above this many matches the search is refused: nobody picks an element out of that many rows.</summary>
        public const int MaxResults = 5000;

        /// <summary>What the Model column shows for a kernel element: Application Explorer lists them under System Documentation.</summary>
        public const string KernelModel = "System";

        private readonly Func<Type> metadataType;

        /// <param name="metadataType">The root metadata type: <c>typeof(AxEnum)</c>...</param>
        public ElementSearchEngine(Type metadataType)
            : this(() => metadataType)
        {
        }

        /// <param name="metadataType">Gives the root metadata type, asked at each search: another field can choose it.</param>
        public ElementSearchEngine(Func<Type> metadataType)
        {
            this.metadataType = metadataType;
        }

        public Task<IReadOnlyList<ElementSearchResult>> SearchAsync(SearchQuery query)
        {
            string text = query?.Text?.Trim() ?? string.Empty;
            var type = metadataType();
            return Task.Run(() => Search(text, type));
        }

        private static IReadOnlyList<ElementSearchResult> Search(string text, Type type)
        {
            if (text.Length == 0)
            {
                throw new InvalidOperationException("Enter a name, or a part of one, to find.");
            }

            IReadOnlyList<MetadataSearchResult> elements = MetadataSearch.Search(text, type);
            if (elements.Count > MaxResults)
            {
                throw new InvalidOperationException("More than " + MaxResults.ToString("N0") + " names match. Make the filter more specific.");
            }

            return elements.Select(x => new ElementSearchResult(x.Name, ModelOf(x))).ToList();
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
