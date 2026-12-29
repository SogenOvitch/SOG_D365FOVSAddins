using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;

namespace D365Addins.SharedUtils
{
    /// <summary>Base enums: reading one by name, kernel ones included, and the values its extensions add.</summary>
    public static class BaseEnums
    {
        /// <summary>The enum with that name (case ignored), from the models or the kernel (NoYes), or null when there is none.</summary>
        public static AxEnum Read(string name)
        {
            return MetadataSearch.Read<AxEnum>(name);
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
