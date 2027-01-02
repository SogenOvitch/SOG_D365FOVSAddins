using D365KnowledgeBase.XppCodeGen;

using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>A unique index of a table: fields that identify a record, with the X++ type of each.</summary>
    public sealed class TableKey
    {
        private TableKey(string indexName, IReadOnlyList<XppField> fields)
        {
            IndexName = indexName;
            Fields = fields;
        }

        public string IndexName { get; }

        public IReadOnlyList<XppField> Fields { get; }

        /// <summary>The keys of a table, the best to find a record with first: the primary index, then the alternate keys.</summary>
        public static IReadOnlyList<TableKey> Of(AxTable table)
        {
            return table.Indexes
                .Where(x => x.AllowDuplicates == NoYes.No && x.Enabled == NoYes.Yes)
                .OrderByDescending(x => string.Equals(x.Name, table.PrimaryIndex, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(x => x.AlternateKey == NoYes.Yes)
                .Select(x => Of(table, x))
                .Where(x => x != null)
                .ToList();
        }

        public override string ToString()
        {
            return IndexName + " (" + string.Join(", ", Fields.Select(x => x.Name)) + ")";
        }

        /// <summary>Null when a field is not of the table itself, or has no type to declare.</summary>
        private static TableKey Of(AxTable table, AxTableIndex index)
        {
            var fields = index.Fields
                // The company and the partition are in every select already.
                .Where(x => x.IncludedColumn == NoYes.No && !Is(x.DataField, "DataAreaId") && !Is(x.DataField, "Partition"))
                .Select(x => new XppField(TypeOf(table, x.DataField), x.DataField))
                .ToList();

            return fields.Count == 0 || fields.Any(x => x.Type == null) ? null : new TableKey(index.Name, fields);
        }

        private static string TypeOf(AxTable table, string fieldName)
        {
            if (Is(fieldName, "RecId")) return "RefRecId";

            var field = table.Fields.FirstOrDefault(x => Is(x.Name, fieldName));
            if (field == null) return null;
            if (!string.IsNullOrEmpty(field.ExtendedDataType)) return field.ExtendedDataType;

            switch (field)
            {
                case AxTableFieldEnum enumField: return string.IsNullOrEmpty(enumField.EnumType) ? null : enumField.EnumType;
                case AxTableFieldString _: return "str";
                case AxTableFieldInt _: return "int";
                case AxTableFieldInt64 _: return "int64";
                case AxTableFieldReal _: return "real";
                case AxTableFieldDate _: return "date";
                case AxTableFieldTime _: return "timeOfDay";
                case AxTableFieldUtcDateTime _: return "utcdatetime";
                case AxTableFieldGuid _: return "guid";
                default: return null;
            }
        }

        private static bool Is(string name, string expected)
        {
            return string.Equals(name, expected, StringComparison.OrdinalIgnoreCase);
        }
    }
}
