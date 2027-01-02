using D365Addins.SharedUtils;

using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateMethods
{
    /// <summary>The methods of the catalog that go into the element, to tick.</summary>
    [DesignerCategory("Code")]
    internal sealed class TemplatesPage : ListPage<TemplatesPage.TemplateRow>
    {
        private readonly ComboBox keyBox;
        private MethodOwner owner;

        public TemplatesPage()
            : base("Methods", "Those in grey are in the element already, or cannot be written for it.")
        {
            Caption = "Methods";
            AllowAddRemove = false;
            AllowReorder = false;

            WizardScale scale = WizardScale.For(this);
            var addColumn = new DataGridViewCheckBoxColumn
            {
                Name = nameof(TemplateRow.Add),
                HeaderText = "Add",
                DataPropertyName = nameof(TemplateRow.Add),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            };
            addColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            scale.SetWidth(addColumn, 50);
            AddColumn(addColumn, isMain: true);

            var nameColumn = new DataGridViewTextBoxColumn
            {
                Name = nameof(TemplateRow.Name),
                HeaderText = "Method",
                DataPropertyName = nameof(TemplateRow.Name),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                ReadOnly = true,
            };
            scale.SetWidth(nameColumn, 110);
            AddColumn(nameColumn);

            AddColumn(new DataGridViewTextBoxColumn
            {
                Name = nameof(TemplateRow.Description),
                HeaderText = "Description",
                DataPropertyName = nameof(TemplateRow.Description),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                ReadOnly = true,
            });

            keyBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            InsertFieldRow(0, "Key", true, keyBox);
            SetFieldHint(keyBox, "The unique index whose fields find and exist take as parameters.");
        }

        /// <summary>Whether at least one has to be ticked: nothing else can be added to the element.</summary>
        [Browsable(false)]
        public bool IsRequired { get; set; }

        /// <summary>The methods ticked.</summary>
        [Browsable(false)]
        public IEnumerable<XppMethod> Methods => Items.Where(x => x.Add).Select(x => x.Template.Build(Target));

        private MethodTemplateTarget Target => new MethodTemplateTarget(owner.Kind, owner.Name, (keyBox.SelectedItem as TableKey)?.Fields);

        public void Clear()
        {
            owner = null;
            SetItems(new TemplateRow[0]);
        }

        /// <summary>Shows the templates of the element. Coming back to the same one keeps what was ticked.</summary>
        public void Show(MethodOwner element)
        {
            Description = "Tick the methods to add to " + element.Name + ".";
            if (owner != null && owner.Kind == element.Kind && owner.Name == element.Name) return;

            owner = element;
            keyBox.Items.Clear();
            keyBox.Items.AddRange(element.Keys.ToArray<object>());
            if (keyBox.Items.Count > 0) keyBox.SelectedIndex = 0;
            SetFieldRowVisible(keyBox, keyBox.Items.Count > 0);

            SetItems(element.Templates.Select(x =>
                new TemplateRow(x, element.Has(x.Name) ? element.Name + " has this method already." : x.Problem(Target))));
        }

        protected override bool IsLocked(TemplateRow row)
        {
            return row.Problem != null;
        }

        protected override Control ValidateFields()
        {
            Control invalid = base.ValidateFields();
            if (invalid != null || !IsRequired || Items.Any(x => x.Add)) return invalid;

            MarkInvalid(Grid, "Tick at least one method.");
            return Grid;
        }

        internal sealed class TemplateRow : ObservableModel
        {
            private bool add;

            public TemplateRow(MethodTemplate template, string problem)
            {
                Template = template;
                Problem = problem;
            }

            [Browsable(false)]
            public MethodTemplate Template { get; }

            /// <summary>Why it cannot be added, or null.</summary>
            [Browsable(false)]
            public string Problem { get; }

            public bool Add
            {
                get { return add; }
                set { SetField(ref add, value); }
            }

            public string Name => Template.Name;

            public string Description => Problem ?? Template.Description;
        }
    }
}
