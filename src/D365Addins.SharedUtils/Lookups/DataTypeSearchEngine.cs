using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The search behind a data type lookup: the base types of X++, then the extended data types and the base
    /// enums, kernel ones included. Hand it to a <see cref="DataTypeLookupProvider"/>.
    ///
    /// <para>The search box takes what Application Explorer's takes (<see cref="MetadataFilter"/>): a part of the
    /// name, a regular expression, or filters such as type:enum or model:"Application Suite".</para>
    /// </summary>
    public sealed class DataTypeSearchEngine : ISearchEngine<SearchQuery, DataTypeSearchResult>
    {
        /// <summary>Above this many matches the search is refused: nobody picks a type out of that many rows.</summary>
        public const int MaxResults = 5000;

        // The base type of an extended data type is only known once it is read. Kept: a lookup is searched many times.
        private readonly ConcurrentDictionary<string, string> edtKinds = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public Task<IReadOnlyList<DataTypeSearchResult>> SearchAsync(SearchQuery query)
        {
            string text = query == null || query.Text == null ? string.Empty : query.Text.Trim();
            return Task.Run(() => Search(text));
        }

        private IReadOnlyList<DataTypeSearchResult> Search(string text)
        {
            if (text.Length == 0)
            {
                throw new InvalidOperationException("Enter a name, or a part of one, to find.");
            }
            MetadataFilter filter = MetadataFilter.Parse(text);

            List<DataTypeSearchResult> rows = XppBaseTypes.Search(filter)
                .Select(name => new DataTypeSearchResult(name, "Base type"))
                .ToList();
            IReadOnlyList<MetadataSearchResult> elements = MetadataSearch.Search(filter, typeof(AxEdt), typeof(AxEnum));
            if (rows.Count + elements.Count > MaxResults)
            {
                throw new InvalidOperationException("More than " + MaxResults.ToString("N0") + " data types match. Make the filter more specific.");
            }

            var kinds = new string[elements.Count];
            try
            {
                Parallel.For(0, elements.Count, i => kinds[i] = KindOf(elements[i]));
            }
            catch (AggregateException ex)
            {
                throw ex.Flatten().InnerExceptions.First();
            }

            for (int i = 0; i < elements.Count; i++)
            {
                rows.Add(new DataTypeSearchResult(elements[i].Name, kinds[i]));
            }
            return rows;
        }

        private string KindOf(MetadataSearchResult element)
        {
            if (element.MetadataType == typeof(AxEnum))
            {
                return "Base Enum";
            }
            return edtKinds.GetOrAdd(element.Name, name => EdtKind(MetadataSearch.Read(element)));
        }

        /// <summary>"EDT String" for an AxEdtString, and so on: the names Visual Studio gives the kinds of extended data type.</summary>
        private static string EdtKind(object edt)
        {
            const string prefix = "AxEdt";
            string type = edt == null ? string.Empty : edt.GetType().Name;
            if (!type.StartsWith(prefix, StringComparison.Ordinal) || type.Length == prefix.Length)
            {
                return "Extended Data Type";
            }

            string kind = type.Substring(prefix.Length);
            switch (kind)
            {
                case "Int": return "EDT Integer";
                case "UtcDateTime": return "EDT DateTime";
                default: return "EDT " + kind;
            }
        }
    }
}
