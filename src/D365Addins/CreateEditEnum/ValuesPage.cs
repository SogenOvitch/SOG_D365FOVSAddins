using D365Addins.SharedUtils;

using D365KnowledgeBase.XppCodeGen;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateEditEnum
{
    /// <summary>The values of the enum, with their labels. Those that cannot be changed from the project are only shown.</summary>
    [DesignerCategory("Code")]
    internal sealed class ValuesPage : ListPage<ValuesPage.ValueRow>
    {
        private readonly RowLabelSource labelSource;
        private readonly RowLabelColumns labelColumns;
        private readonly DataGridViewColumn valueColumn;
        private readonly DataGridViewColumn definedInColumn;

        private List<string> loadedNames = new List<string>();
        private string enumName = string.Empty;
        private string enumLabelId;

        public ValuesPage(LabelSearchEngine labels, LabelLookupProvider labelLookup)
            : base("Values", "The label of a new value is created with its texts, unless its ID is one that exists.")
        {
            Caption = "Values";
            WizardScale scale = WizardScale.For(this);

            AddColumn(new DataGridViewTextBoxColumn
            {
                Name = nameof(ValueRow.Name),
                HeaderText = "Name",
                DataPropertyName = nameof(ValueRow.Name),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            }, isMain: true);

            valueColumn = new DataGridViewTextBoxColumn
            {
                Name = nameof(ValueRow.Value),
                HeaderText = "Value",
                DataPropertyName = nameof(ValueRow.Value),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            };
            scale.SetWidth(valueColumn, 60);
            AddColumn(valueColumn);

            definedInColumn = new DataGridViewTextBoxColumn
            {
                Name = nameof(ValueRow.DefinedIn),
                HeaderText = "Defined in",
                DataPropertyName = nameof(ValueRow.DefinedIn),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                ReadOnly = true,
            };
            definedInColumn.DefaultCellStyle.ForeColor = WizardTheme.HintForeColor;
            AddColumn(definedInColumn);

            labelSource = new RowLabelSource(labels);
            labelColumns = new RowLabelColumns(Grid, labelSource);
            AddColumn(labelColumns.IdColumn);
            Lookups.Attach(Grid, labelColumns.IdColumn, labelLookup);
        }

        /// <summary>The names of the values the enum had that the user took out.</summary>
        [Browsable(false)]
        public IEnumerable<string> RemovedNames =>
            loadedNames.Except(Items.Select(x => x.PreviousName), StringComparer.OrdinalIgnoreCase);

        /// <summary>The values to write, those that are only shown left out.</summary>
        [Browsable(false)]
        public IEnumerable<EnumValueSpec> Values => OwnRows.Select(x =>
            new EnumValueSpec(x.PreviousName, x.Name, x.Label.Reference, valueColumn.Visible ? ValueOf(x) : null));

        /// <summary>The labels to create, one of each.</summary>
        public IEnumerable<LabelComponent> NewLabels(string description)
        {
            return OwnRows.Where(x => x.Label.IsNew)
                .GroupBy(x => x.Label.Id, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.First().Label.Component(description));
        }

        private IEnumerable<ValueRow> OwnRows => Items.Where(x => x.IsOwn);

        /// <summary>Where new labels go, and where the IDs are looked up.</summary>
        public void UseLabels(D365Project project, D365LabelFile labelFile)
        {
            labelColumns.Use(project, labelFile);
        }

        /// <summary>Replaces the rows with the values of an enum; none for a new one.</summary>
        public void SetValues(IEnumerable<EnumValueOrigin> values)
        {
            var rows = values.Select(x => new ValueRow(x, labelSource)).ToList();

            loadedNames = rows.Where(x => x.IsOwn).Select(x => x.PreviousName).ToList();
            definedInColumn.Visible = rows.Any(x => !x.IsOwn);
            SetItems(rows);
        }

        /// <param name="name">The labels suggested are named after it.</param>
        /// <param name="labelId">The label ID of the enum itself, which a value cannot take; null when it is not created here.</param>
        /// <param name="isNumbered">Whether the values have integers to choose.</param>
        public void Show(string name, string labelId, bool isNumbered)
        {
            enumName = name;
            enumLabelId = labelId;
            valueColumn.Visible = isNumbered;
            foreach (ValueRow row in OwnRows) row.SuggestLabel(enumName);
        }

        protected override ValueRow CreateItem()
        {
            int next = Items.Select(x => ValueOf(x) ?? -1).DefaultIfEmpty(-1).Max() + 1;
            var row = new ValueRow(next, labelSource);
            row.SuggestLabel(enumName);
            return row;
        }

        protected override void OnItemsChanged(EventArgs e)
        {
            // The label suggested follows the name.
            foreach (ValueRow row in OwnRows) row.SuggestLabel(enumName);
            base.OnItemsChanged(e);
        }

        protected override bool IsLocked(ValueRow row)
        {
            return !row.IsOwn;
        }

        protected override Control ValidateFields()
        {
            Control firstInvalid = base.ValidateFields();
            if (OwnRows.Any()) return firstInvalid;

            Grid.GridErrorText = "Add at least one value.";
            return firstInvalid ?? Grid;
        }

        protected override string ValidateItem(ValueRow row)
        {
            if (!row.IsOwn) return null;

            if (row.Name.Length == 0) return "Name is required.";
            if (!XppNaming.IsIdentifier(row.Name)) return row.Name + " is not valid: use letters, digits and underscores, and start with a letter.";
            if (Items.Any(x => x != row && string.Equals(x.Name, row.Name, StringComparison.OrdinalIgnoreCase)))
                return "The enum has two values named " + row.Name + ".";

            if (valueColumn.Visible)
            {
                int? value = ValueOf(row);
                if (value == null) return "Value must be a whole number, 0 or more.";
                if (Items.Any(x => x != row && ValueOf(x) == value)) return "Two names have the value " + value + ".";
            }

            return row.Label.Problem() ?? (row.Label.IsNew ? SharedLabelProblem(row) : null);
        }

        /// <summary>A label is created once: two rows cannot give it different texts.</summary>
        private string SharedLabelProblem(ValueRow row)
        {
            string id = row.Label.Id;
            bool isTaken = string.Equals(id, enumLabelId, StringComparison.OrdinalIgnoreCase) ||
                OwnRows.Any(x => x != row && string.Equals(x.Label.Id, id, StringComparison.OrdinalIgnoreCase) &&
                                 labelSource.Languages.Any(language => (x.Label.TextIn(language) ?? string.Empty) != (row.Label.TextIn(language) ?? string.Empty)));
            return isTaken ? "The label ID " + id + " is already given to another label of this wizard." : null;
        }

        private static int? ValueOf(ValueRow row)
        {
            return int.TryParse(row.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : (int?)null;
        }

        internal sealed class ValueRow : ObservableModel, ILabelledRow
        {
            private string name = string.Empty;
            private string value;

            /// <summary>A value to add.</summary>
            public ValueRow(int value, RowLabelSource labels)
            {
                this.value = value.ToString(CultureInfo.InvariantCulture);
                IsOwn = true;
                DefinedIn = "New";
                Label = new RowLabel(labels);
            }

            /// <summary>One the enum has.</summary>
            public ValueRow(EnumValueOrigin origin, RowLabelSource labels)
            {
                PreviousName = origin.Value.Name;
                name = origin.Value.Name;
                value = origin.Value.Value.ToString(CultureInfo.InvariantCulture);
                IsOwn = origin.IsOwn;
                DefinedIn = origin.DefinedIn;
                Label = new RowLabel(labels);
                Label.Load(origin.Value.Label);
            }

            /// <summary>Its name in the enum, or null for a value to add.</summary>
            [Browsable(false)]
            public string PreviousName { get; }

            /// <summary>Whether it can be changed.</summary>
            [Browsable(false)]
            public bool IsOwn { get; }

            [Browsable(false)]
            public RowLabel Label { get; }

            public string DefinedIn { get; }

            public string Name
            {
                get { return name; }
                set { SetField(ref name, (value ?? string.Empty).Trim()); }
            }

            public string Value
            {
                get { return value; }
                set { SetField(ref this.value, (value ?? string.Empty).Trim()); }
            }

            public void SuggestLabel(string enumName)
            {
                Label.Suggest(Name.Length == 0 ? string.Empty : enumName + "_" + Name);
            }
        }
    }
}
