using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.Core;

using System.Collections.Generic;

namespace D365Addins.SharedUtils
{
    /// <summary>Base enums: reading one by name, kernel ones included, and the values its extensions add.</summary>
    public static class BaseEnums
    {
        /// <summary>The enum with that name (case ignored), from the models or the kernel (NoYes), or null when there is none.</summary>
        public static AxEnum Read(string name)
        {
            if (!MetadataSearch.Exists(name, typeof(AxEnum))) return null;

            name = name.Trim();
            return MetaModelUtils.MetaModelService.GetEnum(name) ?? StaticMetaModelService.GetEnum(name);
        }

        /// <summary>
        /// The values of the enum, then those of each of its extensions, as written: an extensible enum's integers are
        /// assigned per environment (<c>ENUMVALUETABLE</c>) and can differ from these. Empty when there is no such enum.
        /// </summary>
        public static IList<AxEnumValue> ValuesOf(string enumName)
        {
            var values = new List<AxEnumValue>();
            AxEnum axEnum = Read(enumName);
            if (axEnum == null) return values;

            AddAll(values, axEnum.EnumValues);
            if (MetaModelUtils.MetadataProvider != null)
            {
                foreach (string extension in ExtensionUtils.NamesOf(MetaModelUtils.MetadataProvider.EnumExtensions, axEnum.Name))
                {
                    AddAll(values, MetaModelUtils.MetaModelService.GetEnumExtension(extension)?.EnumValues);
                }
            }
            return values;
        }

        private static void AddAll(List<AxEnumValue> values, IEnumerable<AxEnumValue> more)
        {
            if (more == null) return;
            foreach (AxEnumValue value in more)
            {
                if (value != null) values.Add(value);
            }
        }
    }
}
