using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;

using System;
using System.Collections.Generic;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The field type for each kind of EDT: the designer's New command for it, and the metadata class. The same pairs
    /// as <c>Table.MergeCore</c>, which builds the field when an EDT is dropped on a table.
    /// </summary>
    public sealed class TableFieldTypes
    {
        private static readonly Dictionary<EdtKind, TableFieldTypes> ByKind = new Dictionary<EdtKind, TableFieldTypes>
        {
            { EdtKind.String, new TableFieldTypes("String", FieldString.DomainClassId, () => new AxTableFieldString()) },
            { EdtKind.Integer, new TableFieldTypes("Integer", FieldInt.DomainClassId, () => new AxTableFieldInt()) },
            { EdtKind.Int64, new TableFieldTypes("Int64", FieldInt64.DomainClassId, () => new AxTableFieldInt64()) },
            { EdtKind.Real, new TableFieldTypes("Real", FieldReal.DomainClassId, () => new AxTableFieldReal()) },
            { EdtKind.Enum, new TableFieldTypes("Enum", FieldEnum.DomainClassId, () => new AxTableFieldEnum()) },
            { EdtKind.Date, new TableFieldTypes("Date", FieldDate.DomainClassId, () => new AxTableFieldDate()) },
            { EdtKind.Time, new TableFieldTypes("Time", FieldTime.DomainClassId, () => new AxTableFieldTime()) },
            { EdtKind.UtcDateTime, new TableFieldTypes("Utc Date Time", FieldUtcDateTime.DomainClassId, () => new AxTableFieldUtcDateTime()) },
            { EdtKind.Guid, new TableFieldTypes("Guid", FieldGuid.DomainClassId, () => new AxTableFieldGuid()) },
            { EdtKind.Container, new TableFieldTypes("Container", FieldContainer.DomainClassId, () => new AxTableFieldContainer()) },
        };

        private readonly Func<AxTableField> factory;

        private TableFieldTypes(string displayText, Guid domainClassId, Func<AxTableField> factory)
        {
            DisplayText = displayText;
            DomainClassId = domainClassId;
            this.factory = factory;
        }

        /// <summary>The name of the designer's New command, such as "Utc Date Time".</summary>
        public string DisplayText { get; }

        /// <summary>The designer's id for the field, as its New commands know it.</summary>
        public Guid DomainClassId { get; }

        /// <summary>Every field type, one per kind of EDT.</summary>
        public static IEnumerable<TableFieldTypes> All => ByKind.Values;

        public static TableFieldTypes Of(AxEdt edt)
        {
            EdtKind? kind = ExtendedDataTypes.KindOf(edt);
            TableFieldTypes fieldType;

            if (kind.HasValue && ByKind.TryGetValue(kind.Value, out fieldType)) return fieldType;

            throw new InvalidOperationException("No field type for extended data type " + edt.Name + " (" +
                edt.GetType().Name + ").");
        }

        /// <summary>
        /// A field of the EDT, as Visual Studio's designer leaves it once the EDT is set: IgnoreEDTRelation Yes
        /// (<c>FieldEDTChangeRule</c>), and for an Enum field the base enum of the EDT (<c>FieldEnumEDTChangeRule</c>).
        /// </summary>
        public AxTableField Create(AxEdt edt, string fieldName)
        {
            var field = factory();
            field.Name = fieldName;
            field.ExtendedDataType = edt.Name;
            field.IgnoreEDTRelation = NoYes.Yes;

            var enumField = field as AxTableFieldEnum;
            var enumEdt = edt as AxEdtEnum;
            if (enumField != null && enumEdt != null && !string.IsNullOrEmpty(enumEdt.EnumType))
            {
                enumField.EnumType = enumEdt.EnumType;
            }
            return field;
        }
    }
}
