using D365KnowledgeBase.Labels;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;

namespace D365Addins.SharedUtils
{
    /// <summary>The labels data types carry: what a field or a parameter of that type shows when it has none of its own.</summary>
    public static class DataTypeLabels
    {
        /// <summary>
        /// The label reference (@SYS7149, @File:Id) of an extended data type or a base enum. An EDT without a label has
        /// that of the EDT it extends, and so on up, then that of its base enum. Null when there is none: a base type
        /// has no label, and a text written in place of a reference is not one.
        /// </summary>
        public static string ReferenceOf(string type)
        {
            string label = LabelOf(type);
            return LabelReference.IsWellFormed(label) ? label : null;
        }

        private static string LabelOf(string type)
        {
            // Visual Studio refuses a loop of Extends, but a model being edited can hold anything: stop on one.
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string enumName = null;
            var edt = MetadataSearch.Read<AxEdt>(type);

            if (edt == null) enumName = type;
            while (edt != null && seen.Add(edt.Name))
            {
                if (!string.IsNullOrWhiteSpace(edt.Label)) return edt.Label;

                if (string.IsNullOrWhiteSpace(enumName)) enumName = (edt as AxEdtEnum)?.EnumType;
                edt = MetadataSearch.Read<AxEdt>(edt.Extends);
            }
            return MetadataSearch.Read<AxEnum>(enumName)?.Label;
        }
    }
}
