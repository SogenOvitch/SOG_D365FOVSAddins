using D365KnowledgeBase.XppTemplate;

using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateContractsFromJson
{
    /// <summary>The name of each class to generate. That of the root comes from the first page and is only shown.</summary>
    [DesignerCategory("Code")]
    internal sealed class ClassesPage : ListPage<ClassesPage.ClassRow>
    {
        private readonly Control warningsHeader;
        private readonly TextBox warningsBox;

        private JsonContracts contracts;

        public ClassesPage()
            : base("Classes", "One per object of the JSON. Objects of the same shape share a class.")
        {
            Caption = "Data contracts";
            Description = "Name the data contract of each object. Each key becomes a variable with its parm method.";
            AllowAddRemove = false;
            AllowReorder = false;

            WizardScale scale = WizardScale.For(this);
            AddColumn(ReadOnlyColumn(nameof(ClassRow.Places), "JSON object", DataGridViewAutoSizeColumnMode.Fill));
            AddColumn(new DataGridViewTextBoxColumn
            {
                Name = nameof(ClassRow.ClassName),
                HeaderText = "Class name",
                DataPropertyName = nameof(ClassRow.ClassName),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            }, isMain: true);
            DataGridViewColumn members = ReadOnlyColumn(nameof(ClassRow.Members), "Variables", DataGridViewAutoSizeColumnMode.None);
            scale.SetWidth(members, 80);
            AddColumn(members);

            warningsHeader = TemplateTheme.CreateListHeader("To check", "The JSON does not say everything about these. Correct the classes afterwards if need be.", null, scale);
            warningsBox = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                BackColor = WizardTheme.ContentBackColor,
            };
            AddRow(warningsHeader);
            AddRow(warningsBox);
        }

        /// <summary>A check of a class name against the metadata: what is wrong with it, or null.</summary>
        [Browsable(false)]
        public Func<string, string> ClassNameCheck { get; set; }

        /// <summary>
        /// Shows the classes. Names that were not changed follow <paramref name="rootName"/>, the class of the root.
        /// </summary>
        public void Show(JsonContracts read, string rootName)
        {
            if (read != contracts)
            {
                contracts = read;
                SetItems(read.Classes.Select((contract, i) => new ClassRow(contract, i == 0)));

                warningsBox.Lines = read.Warnings.ToArray();
                warningsHeader.Visible = read.Warnings.Count > 0;
                warningsBox.Visible = read.Warnings.Count > 0;
                int lines = Math.Min(Math.Max(read.Warnings.Count, 2), 5);
                warningsBox.Height = lines * TextRenderer.MeasureText("X", warningsBox.Font).Height + 8;
            }

            string prefix = rootName.EndsWith(JsonContracts.ClassSuffix, StringComparison.OrdinalIgnoreCase)
                ? rootName.Substring(0, rootName.Length - JsonContracts.ClassSuffix.Length)
                : rootName;
            foreach (ClassRow row in Items)
            {
                row.Suggest(row.IsRoot ? rootName : JsonContracts.ClassNameFor(prefix + row.Contract.Name));
            }
        }

        protected override bool IsLocked(ClassRow row)
        {
            return row.IsRoot;
        }

        protected override string ValidateItem(ClassRow row)
        {
            return contracts.ProblemOf(row.Contract) ?? ClassNameCheck?.Invoke(row.ClassName);
        }

        private static DataGridViewColumn ReadOnlyColumn(string property, string header, DataGridViewAutoSizeColumnMode sizeMode)
        {
            var column = new DataGridViewTextBoxColumn
            {
                Name = property,
                HeaderText = header,
                DataPropertyName = property,
                AutoSizeMode = sizeMode,
                ReadOnly = true,
            };
            column.DefaultCellStyle.ForeColor = WizardTheme.HintForeColor;
            return column;
        }

        internal sealed class ClassRow : ObservableModel
        {
            private string suggested;

            public ClassRow(JsonContractClass contract, bool isRoot)
            {
                Contract = contract;
                IsRoot = isRoot;
                suggested = contract.ClassName;
            }

            [Browsable(false)]
            public JsonContractClass Contract { get; }

            [Browsable(false)]
            public bool IsRoot { get; }

            public string Places => string.Join(", ", Contract.Places);

            public int Members => Contract.MemberCount;

            public string ClassName
            {
                get { return Contract.ClassName; }
                set
                {
                    string name = (value ?? string.Empty).Trim();
                    if (name == Contract.ClassName) return;

                    Contract.ClassName = name;
                    OnPropertyChanged();
                }
            }

            /// <summary>Gives it that name, unless the user gave it another one than the last suggested.</summary>
            public void Suggest(string name)
            {
                if (ClassName == suggested) ClassName = name;
                suggested = name;
            }
        }
    }
}
