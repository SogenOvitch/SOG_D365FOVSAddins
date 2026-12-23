using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// A filter as Application Explorer's search box reads it (its FilterStringParser and NodeFilters).
    /// <list type="bullet">
    /// <item>A text without a colon is a name: found anywhere in the element name, or used as a regular expression
    /// when it holds one of . [ ] * ^ $ ( ) | { } \. Case is ignored.</item>
    /// <item>"name:x", "model:x" (or "m:"), "type:x" (or "t:") can be combined, with several values separated by commas
    /// and a value with spaces in quotes: model:"Application Suite",Retail type:table Cust.</item>
    /// <item>A model is matched on its display name, like a name. A type is the name of the element type, singular or
    /// plural, as Application Explorer shows it (table, base enum, extended data type) or one of its shortcuts
    /// (t, c, v, q, de, enum, edt).</item>
    /// </list>
    /// Application Explorer also accepts modifieddate and extensionpoint; they are refused here.
    /// </summary>
    public sealed class MetadataFilter
    {
        private const string InvalidSyntax = "Invalid filter syntax.";

        private static readonly Regex Pieces = new Regex("(?<filterName>[^\\s:]+):([\\s]*)(?<filterArguments>(([^\\s\"]|\"[^\"]+\"),?)+)", RegexOptions.CultureInvariant);
        private static readonly char[] RegexCharacters = { '.', '[', ']', '*', '^', '$', '(', ')', '|', '{', '}', '\\' };

        // What Application Explorer calls the element types whose name is not simply the type name, and its shortcuts.
        private static readonly Dictionary<Type, string> TypeTitles = new Dictionary<Type, string>
        {
            { typeof(AxEnum), "base enum" },
            { typeof(AxEdt), "extended data type" },
            { typeof(AxDataEntityView), "data entity" },
            { typeof(AxMacroDictionary), "macro" },
            { typeof(AxMenuItemDisplay), "display" },
            { typeof(AxMenuItemOutput), "output" },
            { typeof(AxMenuItemAction), "action" },
        };
        private static readonly Dictionary<string, Type> TypeShortcuts = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
        {
            { "t", typeof(AxTable) }, { "c", typeof(AxClass) }, { "v", typeof(AxView) }, { "q", typeof(AxQuery) },
            { "de", typeof(AxDataEntityView) }, { "enum", typeof(AxEnum) }, { "edt", typeof(AxEdt) },
        };

        private readonly string name;
        private readonly Regex nameExpression;
        private readonly List<string> models = new List<string>();
        private readonly List<Regex> modelExpressions = new List<Regex>();
        private readonly List<string> types = new List<string>();

        private MetadataFilter(string name, IEnumerable<string> models, IEnumerable<string> types)
        {
            this.name = string.IsNullOrEmpty(name) ? null : name;
            nameExpression = ExpressionOf(this.name);

            foreach (string model in models.Where(model => model.Length > 0))
            {
                this.models.Add(model);
                modelExpressions.Add(ExpressionOf(model));
            }
            this.types.AddRange(types.Where(type => type.Length > 0).Select(Squeeze));
        }

        /// <summary>The name part of the filter; null when there is none.</summary>
        public string Name
        {
            get { return name; }
        }

        /// <summary>True when the filter names models.</summary>
        public bool HasModels
        {
            get { return models.Count > 0; }
        }

        /// <summary>True when the filter names element types.</summary>
        public bool HasTypes
        {
            get { return types.Count > 0; }
        }

        /// <summary>True when the filter lets everything through.</summary>
        public bool IsEmpty
        {
            get { return name == null && !HasModels && !HasTypes; }
        }

        /// <exception cref="FormatException">The text is not a valid filter.</exception>
        public static MetadataFilter Parse(string text)
        {
            string rest = Unquote(text);
            if (rest.IndexOf(':') < 0)
            {
                return new MetadataFilter(rest, new string[0], new string[0]);
            }

            string name = null;
            var models = new List<string>();
            var types = new List<string>();
            foreach (Match piece in Pieces.Matches(rest))
            {
                rest = Unquote(rest.Replace(piece.Value, string.Empty));
                List<string> values = piece.Groups["filterArguments"].Value.Replace("\"", string.Empty)
                                           .Split(',').Select(value => value.Trim()).ToList();

                switch (piece.Groups["filterName"].Value.ToLowerInvariant())
                {
                    case "name":
                        // Application Explorer only looks at the first name.
                        name = name ?? values.FirstOrDefault(value => value.Length > 0);
                        break;
                    case "model":
                    case "m":
                        models.AddRange(values);
                        break;
                    case "type":
                    case "t":
                        types.AddRange(values);
                        break;
                    case "modifieddate":
                    case "extensionpoint":
                        throw new FormatException("The " + piece.Groups["filterName"].Value + " filter is not available here.");
                    default:
                        throw new FormatException(InvalidSyntax);
                }
            }

            // What is left over is the name, as long as it is one word and no name was given.
            if (rest.Length > 0)
            {
                if (name != null || rest.IndexOf(':') >= 0 || rest.IndexOf(' ') >= 0)
                {
                    throw new FormatException(InvalidSyntax);
                }
                name = rest;
            }
            return new MetadataFilter(name, models, types);
        }

        public bool MatchesName(string elementName)
        {
            return name == null || Matches(elementName, name, nameExpression);
        }

        /// <summary>True when there is no model filter, or one of its values matches the display name of one of the models.</summary>
        public bool MatchesModels(IEnumerable<ModelInfo> elementModels)
        {
            if (!HasModels)
            {
                return true;
            }
            for (int i = 0; i < models.Count; i++)
            {
                foreach (ModelInfo model in elementModels)
                {
                    if (Matches(model.DisplayName ?? string.Empty, models[i], modelExpressions[i]))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>True when there is no type filter, or one of its values names this element type.</summary>
        public bool MatchesType(Type metadataType)
        {
            if (!HasTypes)
            {
                return true;
            }

            // "Table" from AxTable, and Application Explorer's own word for the type when it has one.
            var titles = new List<string> { Squeeze(metadataType.Name.StartsWith("Ax", StringComparison.Ordinal) ? metadataType.Name.Substring(2) : metadataType.Name) };
            string title;
            if (TypeTitles.TryGetValue(metadataType, out title))
            {
                titles.Add(Squeeze(title));
            }

            foreach (string type in types)
            {
                Type shortcut;
                if (TypeShortcuts.TryGetValue(type, out shortcut) && shortcut == metadataType)
                {
                    return true;
                }
                if (titles.Any(candidate => IsSingularOrPlural(type, candidate)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// How close an element name is to the name typed: 0 the same, 1 starts with it, 2 anything else. A regular
        /// expression has no closest match: always 2.
        /// </summary>
        public int Closeness(string elementName)
        {
            if (name == null || nameExpression != null)
            {
                return 2;
            }
            if (string.Equals(elementName, name, StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }
            return elementName.StartsWith(name, StringComparison.OrdinalIgnoreCase) ? 1 : 2;
        }

        private static bool Matches(string candidate, string text, Regex expression)
        {
            if (expression == null)
            {
                return candidate.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
            }
            try
            {
                return expression.IsMatch(candidate);
            }
            catch (RegexMatchTimeoutException)
            {
                // Application Explorer keeps the element when its expression takes too long.
                return true;
            }
        }

        /// <summary>The regular expression for a filter value, or null when the value is plain text.</summary>
        private static Regex ExpressionOf(string value)
        {
            if (value == null || value.IndexOfAny(RegexCharacters) < 0)
            {
                return null;
            }
            try
            {
                return new Regex(value, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(500));
            }
            catch (ArgumentException)
            {
                throw new FormatException(InvalidSyntax);
            }
        }

        private static bool IsSingularOrPlural(string typed, string title)
        {
            return typed == title || typed + "s" == title || typed == title + "s" || typed == title + "es"
                   || (title.EndsWith("y", StringComparison.Ordinal) && typed == title.Substring(0, title.Length - 1) + "ies");
        }

        /// <summary>Lower case without spaces, so that "Base Enums", "base enum" and "BaseEnum" compare equal.</summary>
        private static string Squeeze(string value)
        {
            return value.Replace(" ", string.Empty).ToLowerInvariant();
        }

        /// <summary>Trimmed, and without the quotes around the whole text.</summary>
        private static string Unquote(string text)
        {
            string trimmed = (text ?? string.Empty).Trim();
            while (trimmed.Length > 1 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
            {
                trimmed = trimmed.Substring(1, trimmed.Length - 2).Trim();
            }
            return trimmed == "\"" ? string.Empty : trimmed;
        }
    }
}
