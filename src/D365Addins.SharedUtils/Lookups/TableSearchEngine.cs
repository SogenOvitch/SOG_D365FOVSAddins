using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Providers;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

// The table type of the metadata, not WizardKit.Templates.TableType (the wizard's own, same names).
using TableType = Microsoft.Dynamics.AX.Metadata.Core.MetaModel.TableType;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The search behind a table lookup: the tables of every model and of the kernel, with their type (Regular,
    /// TempDB, InMemory). Hand it to a <see cref="TableLookupProvider"/>.
    ///
    /// <para>The search box takes what Application Explorer's takes (<see cref="MetadataFilter"/>): a part of the
    /// name, a regular expression, or a filter such as model:"Application Suite".</para>
    /// </summary>
    public sealed class TableSearchEngine : ISearchEngine<SearchQuery, TableSearchResult>
    {
        /// <summary>Above this many matches the search is refused: nobody picks a table out of that many rows.</summary>
        public const int MaxResults = 5000;

        private readonly Task<Dictionary<string, string>> temporaryTables;

        public TableSearchEngine()
        {
            // A table's type is a property of the table. Reading each table found would be slow, so the temporary
            // ones are listed once: a second or two, started now, in the background.
            temporaryTables = Task.Run(() => LoadTemporaryTables());
        }

        public async Task<IReadOnlyList<TableSearchResult>> SearchAsync(SearchQuery query)
        {
            string text = query == null || query.Text == null ? string.Empty : query.Text.Trim();
            if (text.Length == 0)
            {
                throw new InvalidOperationException("Enter a name, or a part of one, to find.");
            }

            Dictionary<string, string> tableTypes = await temporaryTables.ConfigureAwait(false);
            return await Task.Run(() => Search(text, tableTypes)).ConfigureAwait(false);
        }

        private static IReadOnlyList<TableSearchResult> Search(string text, Dictionary<string, string> temporaryTables)
        {
            IReadOnlyList<MetadataSearchResult> tables = MetadataSearch.Search(text, typeof(AxTable));
            if (tables.Count > MaxResults)
            {
                throw new InvalidOperationException("More than " + MaxResults.ToString("N0") + " tables match. Make the filter more specific.");
            }

            return tables.Select(table => new TableSearchResult(table.Name, TableTypeOf(table, temporaryTables))).ToList();
        }

        private static string TableTypeOf(MetadataSearchResult table, Dictionary<string, string> temporaryTables)
        {
            if (table.IsKernel)
            {
                var kernelTable = MetadataSearch.Read(table) as AxTable;
                return kernelTable == null ? string.Empty : kernelTable.TableType.ToString();
            }

            string type;
            return temporaryTables.TryGetValue(table.Name, out type) ? type : TableType.Regular.ToString();
        }

        /// <summary>The TempDB and InMemory tables of the models, by name.</summary>
        private static Dictionary<string, string> LoadTemporaryTables()
        {
            IMetadataProvider metadataProvider = MetaModelUtils.MetadataProvider;
            if (metadataProvider == null)
            {
                throw new InvalidOperationException("No metadata provider: MetaModelUtils.Init() has to run before a table search.");
            }

            var types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (TableType type in new[] { TableType.TempDB, TableType.InMemory })
            {
                foreach (string name in metadataProvider.Tables.GetPrimaryKeysWithFilter("TableType", type.ToString(), null))
                {
                    types[name] = type.ToString();
                }
            }
            return types;
        }
    }
}
