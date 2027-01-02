using D365KnowledgeBase.Labels;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>A row of a grid that has a label: see <see cref="RowLabelColumns"/>.</summary>
    public interface ILabelledRow
    {
        RowLabel Label { get; }
    }

    /// <summary>
    /// The label of one row of a grid: one that exists, whose texts are only shown, or one to create, with its texts
    /// per language. Its ID is the one suggested until the user types another.
    /// </summary>
    public sealed class RowLabel
    {
        private static readonly Regex ValidId = new Regex(@"^[A-Za-z]\w*$", RegexOptions.CultureInvariant);

        private readonly RowLabelSource source;
        private readonly Dictionary<string, string> typed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private bool followsSuggestion = true;
        private string suggestion = string.Empty;
        private string id = string.Empty;
        private string loaded;
        private ExistingLabel existing;

        public RowLabel(RowLabelSource source)
        {
            this.source = source;
        }

        /// <summary>After any change.</summary>
        public event EventHandler Changed;

        /// <summary>
        /// The label. Without <c>@</c> it is an ID of the label file chosen, of a label that exists or not; with it,
        /// the full reference of one that exists. Empty for no label.
        /// </summary>
        public string Id
        {
            get { return id; }
            set
            {
                string wanted = (value ?? string.Empty).Trim();
                if (wanted == id) return;

                followsSuggestion = false;
                SetId(wanted);
            }
        }

        /// <summary>Whether it is a label to create.</summary>
        public bool IsNew => id.Length > 0 && existing == null && !LabelReference.IsReference(id);

        /// <summary>What the metadata refers to the label with; empty for no label.</summary>
        public string Reference => id.Length == 0 || LabelReference.IsReference(id) ? id : source.LabelFile.Reference(id);

        /// <summary>Takes the label of an element that is there: a reference, a text to make a label of, or none.</summary>
        public void Load(string label)
        {
            label = label ?? string.Empty;
            if (label.Length > 0 && !LabelReference.IsReference(label))
            {
                typed[NameProjectLabelPage.PrimaryLanguage] = label;
                return; // the ID suggested
            }

            followsSuggestion = false;
            loaded = label;
            SetId(label);
        }

        /// <summary>The ID for a label nobody has chosen another one for.</summary>
        public void Suggest(string labelId)
        {
            suggestion = labelId;
            if (followsSuggestion) SetId(labelId);
        }

        /// <summary>Looks the label up again: the label file changed, or labels were written.</summary>
        public void Refresh()
        {
            existing = source.Find(id);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public string TextIn(string language)
        {
            if (existing != null)
            {
                return existing.Texts.FirstOrDefault(x => string.Equals(x.Language, language, StringComparison.OrdinalIgnoreCase))?.LabelText;
            }
            return typed.TryGetValue(language, out string text) ? text : null;
        }

        public void SetText(string language, string text)
        {
            if (existing != null) return;

            typed[language] = (text ?? string.Empty).Trim();
            if (id.Length == 0 && typed[language].Length > 0)
            {
                // A text needs a label.
                followsSuggestion = true;
                SetId(suggestion);
                return;
            }
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>What is wrong with it, or null. None is fine, and so is one the element had, whatever it is.</summary>
        public string Problem()
        {
            if (id.Length == 0 || existing != null || id == loaded) return null;
            if (LabelReference.IsReference(id)) return "The label ID " + id + " doesn't exist.";
            if (!ValidId.IsMatch(id)) return "Label ID " + id + " is not valid: use letters, digits and underscores, and start with a letter.";

            string primary = source.Languages.FirstOrDefault(x => string.Equals(x, NameProjectLabelPage.PrimaryLanguage, StringComparison.OrdinalIgnoreCase))
                ?? source.Languages.FirstOrDefault();
            return primary != null && string.IsNullOrWhiteSpace(TextIn(primary)) ? "Label text is required for " + primary + "." : null;
        }

        /// <summary>The label to create. Only for one that <see cref="IsNew"/>.</summary>
        public LabelComponent Component(string description)
        {
            return source.Component(id, source.Languages.Select(x => new LanguageEntry(x, TextIn(x))), description);
        }

        private void SetId(string value)
        {
            id = value ?? string.Empty;
            Refresh();
        }
    }
}
