using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The base types of X++ a variable or a data member can be declared with. They are keywords of the language,
    /// not metadata elements, so <see cref="MetadataSearch"/> does not know them: use this next to it wherever a
    /// data type is searched or validated.
    /// </summary>
    public static class XppBaseTypes
    {
        /// <summary>The base type names, as they are written in code.</summary>
        public static readonly IReadOnlyList<string> Names = new[]
        {
            "boolean", "container", "date", "guid", "int", "int64", "real", "str", "utcdatetime",
        };

        /// <summary>True when <paramref name="name"/> is a base type (case ignored, as X++ does).</summary>
        public static bool Exists(string name)
        {
            return name != null && Names.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The base types whose name passes <paramref name="filter"/>, closest first. None when the filter names
        /// models or element types: a base type is in no model and is no element.
        /// </summary>
        public static IEnumerable<string> Search(MetadataFilter filter)
        {
            if (filter == null)
            {
                throw new ArgumentNullException("filter");
            }
            if (filter.HasModels || filter.HasTypes)
            {
                return Enumerable.Empty<string>();
            }
            return Names.Where(filter.MatchesName).OrderBy(filter.Closeness).ThenBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
