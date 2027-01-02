using D365Addins.SharedUtils;

using D365KnowledgeBase.XppCodeGen;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateOrExtendMethods
{
    /// <summary>The methods the element has, inherits or gets from the system: those to extend, or to override, to tick.</summary>
    [DesignerCategory("Code")]
    internal sealed class ExistingMethodsPage : ListPage<ExistingMethodsPage.MethodRow>
    {
        private readonly TextBox searchBox;
        private IReadOnlyList<MethodRow> rows = new MethodRow[0];

        public ExistingMethodsPage()
            : base("Methods", "Those in grey cannot be added: the last column tells why.")
        {
            Caption = "Existing methods";
            AllowAddRemove = false;
            AllowReorder = false;

            WizardScale scale = WizardScale.For(this);
            AddColumn(MethodColumns.Tick(nameof(MethodRow.Add), scale), isMain: true);
            AddColumn(MethodColumns.Text(nameof(MethodRow.Name), "Method", scale, 180));
            AddColumn(MethodColumns.Text(nameof(MethodRow.Origin), "From", scale, 125));
            AddColumn(MethodColumns.Text(nameof(MethodRow.Detail), "Declaration", scale));

            searchBox = new TextBox();
            searchBox.TextChanged += (s, e) => Filter();
            InsertFieldRow(0, "Search", false, searchBox);
        }

        /// <summary>The methods ticked, those the search leaves out included.</summary>
        [Browsable(false)]
        public IEnumerable<XppMethodHeader> Methods => rows.Where(x => x.Add).Select(x => x.Method.Header);

        public void Clear()
        {
            SetRows(new MethodRow[0]);
        }

        /// <param name="problemOf">Why a method cannot be added, or null.</param>
        /// <param name="startMethod">The one to tick and to show first, or null.</param>
        public void Show(MethodOwner owner, bool inExtension, Func<ExtendableMethod, string> problemOf, string startMethod)
        {
            Description = inExtension
                ? "Tick the methods to run your code before or after, with Chain of Command, or go on without any."
                : "Tick the methods " + owner.Target.Name + " is to override, or go on without any.";
            SetRows(owner.Methods.Select(x => new MethodRow(x, problemOf(x))).ToList());

            var start = rows.FirstOrDefault(x => string.Equals(x.Name, startMethod, StringComparison.OrdinalIgnoreCase));
            if (start == null) return;

            start.Add = start.Problem == null;
            int index = Items.IndexOf(start);
            if (index < Grid.Rows.Count) Grid.CurrentCell = Grid.Rows[index].Cells[1];
        }

        protected override bool IsLocked(MethodRow row)
        {
            return row.Problem != null;
        }

        private void SetRows(IReadOnlyList<MethodRow> all)
        {
            rows = all;
            searchBox.Text = string.Empty;
            Filter();
        }

        private void Filter()
        {
            string text = searchBox.Text.Trim();
            SetItems(rows.Where(x => x.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0));
        }

        internal sealed class MethodRow : ObservableModel
        {
            private bool add;

            public MethodRow(ExtendableMethod method, string problem)
            {
                Method = method;
                Problem = problem;
            }

            [Browsable(false)]
            public ExtendableMethod Method { get; }

            /// <summary>Why it cannot be added, or null.</summary>
            [Browsable(false)]
            public string Problem { get; }

            public bool Add
            {
                get { return add; }
                set { SetField(ref add, value); }
            }

            public string Name => Method.Name;

            public string Origin => Method.Origin;

            public string Detail => Problem ?? Method.Signature;
        }
    }
}
