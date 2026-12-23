using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.Core;

using System;
using System.Collections.Generic;

namespace D365Addins.SharedUtils
{
    /// <summary>Extended data types: their kinds, and reading one by name, kernel ones included.</summary>
    public static class ExtendedDataTypes
    {
        private static readonly Dictionary<EdtKind, Type> MetadataTypes = new Dictionary<EdtKind, Type>
        {
            { EdtKind.String, typeof(AxEdtString) },
            { EdtKind.Integer, typeof(AxEdtInt) },
            { EdtKind.Int64, typeof(AxEdtInt64) },
            { EdtKind.Real, typeof(AxEdtReal) },
            { EdtKind.Enum, typeof(AxEdtEnum) },
            { EdtKind.Date, typeof(AxEdtDate) },
            { EdtKind.Time, typeof(AxEdtTime) },
            { EdtKind.UtcDateTime, typeof(AxEdtUtcDateTime) },
            { EdtKind.Guid, typeof(AxEdtGuid) },
            { EdtKind.Container, typeof(AxEdtContainer) },
        };

        /// <summary>Every kind, in the order of the enum: the order the Type drop-down shows them.</summary>
        public static IEnumerable<EdtKind> Kinds
        {
            get { return (EdtKind[])Enum.GetValues(typeof(EdtKind)); }
        }

        /// <summary>The class of the metadata for a kind: typeof(AxEdtString) for String...</summary>
        public static Type MetadataTypeOf(EdtKind kind)
        {
            return MetadataTypes[kind];
        }

        /// <summary>A new, empty EDT of that kind.</summary>
        public static AxEdt Create(EdtKind kind)
        {
            return (AxEdt)Activator.CreateInstance(MetadataTypeOf(kind));
        }

        /// <summary>The kind of an EDT, or null for null (or a class of EDT this list does not know).</summary>
        public static EdtKind? KindOf(AxEdt edt)
        {
            if (edt == null) return null;

            foreach (KeyValuePair<EdtKind, Type> pair in MetadataTypes)
            {
                if (pair.Value == edt.GetType()) return pair.Key;
            }
            return null;
        }

        /// <summary>"EDT String", "EDT Enum"...: what Visual Studio and the data type lookup call the kinds.</summary>
        public static string DisplayText(EdtKind kind)
        {
            return "EDT " + kind;
        }

        /// <summary>
        /// The EDT with that name (case ignored), from the models or the kernel, or null when there is none.
        /// Any text can be asked about: what cannot be a name is simply not found.
        /// </summary>
        public static AxEdt Read(string name)
        {
            if (!MetadataSearch.Exists(name, typeof(AxEdt))) return null;

            name = name.Trim();
            return MetaModelUtils.MetaModelService.GetExtendedDataType(name) ?? StaticMetaModelService.GetExtendedDataType(name);
        }

        /// <summary>
        /// The base enum behind an enum EDT: its own EnumType, or that of the EDT it extends, and so on up. Null when
        /// <paramref name="edtName"/> names no enum EDT, or when no EDT of the chain gives one.
        /// </summary>
        public static string EnumTypeOf(string edtName)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string name = edtName;

            // Visual Studio refuses a loop of Extends, but a model being edited can hold anything: stop on one.
            while (!string.IsNullOrWhiteSpace(name) && seen.Add(name.Trim()))
            {
                var edt = Read(name) as AxEdtEnum;
                if (edt == null) return null;
                if (!string.IsNullOrWhiteSpace(edt.EnumType)) return edt.EnumType;
                name = edt.Extends;
            }
            return null;
        }

        // ---- String size --------------------------------------------------------------------------------------

        /// <summary>The string size of a new String EDT, and the one an EDT file leaves out (AxEdtString's default).</summary>
        public const int DefaultStringSize = 10;

        /// <summary>The string size of an unlimited string, shown "(Memo)" by Visual Studio.</summary>
        public const int MemoStringSize = -1;

        /// <summary>The largest size Visual Studio accepts (StringSizeDesignTimeTypeConverter: 0 to 1000, or Memo).</summary>
        public const int MaxStringSize = 1000;

        /// <summary>How Visual Studio writes the Memo size.</summary>
        public const string MemoText = "(Memo)";

        /// <summary>A size as Visual Studio shows it: the number, or "(Memo)".</summary>
        public static string StringSizeText(int size)
        {
            return size == MemoStringSize ? MemoText : size.ToString();
        }

        /// <summary>
        /// Reads a size as typed: a whole number from 0 to <see cref="MaxStringSize"/>, or Memo (also "(Memo)" or -1).
        /// </summary>
        public static bool TryParseStringSize(string text, out int size)
        {
            string value = text == null ? string.Empty : text.Trim();
            if (string.Equals(value, MemoText, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "Memo", StringComparison.OrdinalIgnoreCase))
            {
                size = MemoStringSize;
                return true;
            }
            return int.TryParse(value, out size) && (size == MemoStringSize || (size >= 0 && size <= MaxStringSize));
        }

        /// <summary>
        /// The size a String EDT that extends <paramref name="edtName"/> gets, or null when it names no String EDT.
        /// An EDT that extends another inherits its size: it is not written to its file. The size comes from the
        /// chain above, as Visual Studio works it out (EdtStringSizeIsExtensibleChangeRule): the root's, and that of
        /// every EDT of the chain marked StringSizeIsExtensible, the largest winning and Memo above all.
        /// </summary>
        public static int? StringSizeOf(string edtName)
        {
            var edt = Read(edtName) as AxEdtString;
            if (edt == null) return null;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int size = 0;
            while (seen.Add(edt.Name))
            {
                bool isRoot = string.IsNullOrWhiteSpace(edt.Extends);
                if (isRoot || edt.StringSizeIsExtensible == AutoNoYes.Yes)
                {
                    if (edt.StringSize == MemoStringSize || (size != MemoStringSize && edt.StringSize > size))
                    {
                        size = edt.StringSize;
                    }
                }
                if (isRoot) return size;

                edt = Read(edt.Extends) as AxEdtString;
                // A link missing from the chain: Visual Studio falls back to the default size too.
                if (edt == null) return DefaultStringSize;
            }
            return size; // a loop of Extends: what was gathered on the way
        }
    }
}
