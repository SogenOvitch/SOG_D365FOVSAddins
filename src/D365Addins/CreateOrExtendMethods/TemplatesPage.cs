using D365Addins.SharedUtils;

using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateOrExtendMethods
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
            Caption = "New methods";
            AllowAddRemove = false;
            AllowReorder = false;

            WizardScale scale = WizardScale.For(this);
            AddColumn(MethodColumns.Tick(nameof(TemplateRow.Add), scale), isMain: true);
            AddColumn(MethodColumns.Text(nameof(TemplateRow.Name), "Method", scale, 110));
            AddColumn(MethodColumns.Text(nameof(TemplateRow.Description), "Description", scale));

            keyBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            InsertFieldRow(0, "Key", true, keyBox);
            SetFieldHint(keyBox, "The unique index whose fields find and exist take as parameters.");
        }

        /// <summary>The methods ticked.</summary>
        [Browsable(false)]
        public IEnumerable<XppMethod> Methods => Items.Where(x => x.Add).Select(x => x.Template.Build(Target));

        private MethodTemplateTarget Target => new MethodTemplateTarget(owner.Kind, owner.Target.Name, (keyBox.SelectedItem as TableKey)?.Fields);

        public void Clear()
        {
            owner = null;
            SetItems(new TemplateRow[0]);
        }

        /// <param name="problemOf">Why a method of a given name cannot be added, or null.</param>
        public void Show(MethodOwner element, bool inExtension, Func<string, string> problemOf)
        {
            Description = "Tick the methods to write for " + element.Target.Name + ", or go on without any.";

            owner = element;
            keyBox.Items.Clear();
            keyBox.Items.AddRange(element.Keys.ToArray<object>());
            if (keyBox.Items.Count > 0) keyBox.SelectedIndex = 0;
            SetFieldRowVisible(keyBox, keyBox.Items.Count > 0);

            SetItems(element.Templates(inExtension).Select(x => new TemplateRow(x, problemOf(x.Name) ?? x.Problem(Target))));
        }

        protected override bool IsLocked(TemplateRow row)
        {
            return row.Problem != null;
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
