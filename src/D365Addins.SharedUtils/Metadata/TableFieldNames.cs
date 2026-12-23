using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>The names fields already have, so a new one gets its own.</summary>
    public static class TableFieldNames
    {
        /// <summary>
        /// The names of the fields of the table, of every extension of it, and of the designer's document, which also
        /// has those not saved yet. Case is ignored, as for element names everywhere.
        /// </summary>
        public static ISet<string> Taken(TableDesignerContext target)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddAll(names, MetaModelUtils.MetaModelService.GetTable(target.BaseName)?.Fields);

            foreach (string extensionName in ExtensionUtils.NamesOf(MetaModelUtils.MetadataProvider.TableExtensions, target.BaseName))
            {
                AddAll(names, MetaModelUtils.MetaModelService.GetTableExtension(extensionName)?.Fields);
            }

            AddAll(names, target.Fields.Select(x => x.Name));
            return names;
        }

        private static void AddAll(ISet<string> names, IEnumerable<AxTableField> fields)
        {
            if (fields != null) AddAll(names, fields.Select(x => x?.Name));
        }

        private static void AddAll(ISet<string> names, IEnumerable<string> fieldNames)
        {
            foreach (string name in fieldNames.Where(x => x != null))
            {
                names.Add(name);
            }
        }
    }
}
