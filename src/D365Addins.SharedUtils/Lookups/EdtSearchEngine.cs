using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.Core;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The search behind an Extends lookup: the extended data types of one kind, kernel ones included, since an EDT
    /// can only extend one of its own kind. The kind is asked for at each search, so the lookup follows the page's
    /// Type field. Hand it to a <see cref="DataTypeLookupProvider"/>.
    ///
    /// <para>The search box takes what Application Explorer's takes (<see cref="MetadataFilter"/>): a part of the
    /// name, a regular expression, or a filter such as model:"Application Suite".</para>
    /// </summary>
    public sealed class EdtSearchEngine : ISearchEngine<SearchQuery, DataTypeSearchResult>
    {
        /// <summary>Above this many matches the search is refused: nobody picks a type out of that many rows.</summary>
        public const int MaxResults = 5000;

        private readonly Func<EdtKind> kind;

        // The names of the models' EDTs of each kind: an index query of a second or so, done once per kind.
        private readonly ConcurrentDictionary<EdtKind, Lazy<Task<HashSet<string>>>> namesByKind =
            new ConcurrentDictionary<EdtKind, Lazy<Task<HashSet<string>>>>();

        // The kernel's EDTs and their kinds. A few, and they have to be read to know their kind: done once.
        private static readonly Lazy<Dictionary<string, EdtKind>> KernelKinds =
            new Lazy<Dictionary<string, EdtKind>>(LoadKernelKinds);

        /// <param name="kind">Gives the kind to list at the time of the search: the page's Type, typically.</param>
        public EdtSearchEngine(Func<EdtKind> kind)
        {
            if (kind == null) throw new ArgumentNullException("kind");
            this.kind = kind;
        }

        /// <summary>
        /// Starts listing the EDTs of <paramref name="edtKind"/> in the background, so that the lookup opens at once.
        /// Call it when the kind is chosen.
        /// </summary>
        public void Prefetch(EdtKind edtKind)
        {
            NamesOf(edtKind);
        }

        public async Task<IReadOnlyList<DataTypeSearchResult>> SearchAsync(SearchQuery query)
        {
            string text = query == null || query.Text == null ? string.Empty : query.Text.Trim();
            if (text.Length == 0)
            {
                throw new InvalidOperationException("Enter a name, or a part of one, to find.");
            }

            EdtKind edtKind = kind();
            HashSet<string> names = await NamesOf(edtKind).ConfigureAwait(false);
            return await Task.Run(() => Search(text, edtKind, names)).ConfigureAwait(false);
        }

        private static IReadOnlyList<DataTypeSearchResult> Search(string text, EdtKind edtKind, HashSet<string> names)
        {
            string kindText = ExtendedDataTypes.DisplayText(edtKind);
            List<DataTypeSearchResult> rows = MetadataSearch.Search(text, typeof(AxEdt))
                .Where(edt => edt.IsKernel ? IsKernelOfKind(edt.Name, edtKind) : names.Contains(edt.Name))
                .Select(edt => new DataTypeSearchResult(edt.Name, kindText))
                .ToList();

            if (rows.Count > MaxResults)
            {
                throw new InvalidOperationException("More than " + MaxResults.ToString("N0") + " " + kindText + " match. Make the filter more specific.");
            }
            return rows;
        }

        private Task<HashSet<string>> NamesOf(EdtKind edtKind)
        {
            return namesByKind.GetOrAdd(edtKind, key => new Lazy<Task<HashSet<string>>>(() => Task.Run(() => LoadNames(key)))).Value;
        }

        private static HashSet<string> LoadNames(EdtKind edtKind)
        {
            if (MetaModelUtils.MetaModelService == null)
            {
                throw new InvalidOperationException("No metadata service: MetaModelUtils.Init() has to run before an EDT search.");
            }

            IList<string> names = MetaModelUtils.MetaModelService.GetExtendedDataTypeNames(ExtendedDataTypes.MetadataTypeOf(edtKind));
            return new HashSet<string>(names ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        }

        private static bool IsKernelOfKind(string name, EdtKind edtKind)
        {
            EdtKind kernelKind;
            return KernelKinds.Value.TryGetValue(name, out kernelKind) && kernelKind == edtKind;
        }

        private static Dictionary<string, EdtKind> LoadKernelKinds()
        {
            var kinds = new Dictionary<string, EdtKind>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in StaticMetaModelService.ExtendedDataTypeNames())
            {
                EdtKind? edtKind = ExtendedDataTypes.KindOf(StaticMetaModelService.GetExtendedDataType(name));
                if (edtKind.HasValue) kinds[name] = edtKind.Value;
            }
            return kinds;
        }
    }
}
