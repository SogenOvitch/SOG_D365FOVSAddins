using D365Addins.SharedUtils;

using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateOrExtendMethods
{
    /// <summary>
    /// The first page's fields: what the methods are for, an element or a part of a form, and where they are written, the
    /// element itself or an extension class of it.
    /// </summary>
    internal sealed class TargetFields
    {
        private static readonly KindItem[] Kinds =
        {
            new KindItem(XppElementKind.Class, "Class"),
            new KindItem(XppElementKind.Table, "Table"),
            new KindItem(XppElementKind.View, "View"),
            new KindItem(XppElementKind.Map, "Map"),
            new KindItem(XppElementKind.DataEntity, "Data entity"),
            new KindItem(XppElementKind.Form, "Form"),
            new KindItem(XppElementKind.FormDataSource, "Form data source"),
            new KindItem(XppElementKind.FormDataField, "Form data source field"),
            new KindItem(XppElementKind.FormControl, "Form control"),
        };

        private readonly NameProjectLabelPage page;
        private readonly Func<ModelInfo> model;
        private readonly Func<string, string> checkNewClass;

        private readonly ComboBox kindBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox partBox = new TextBox();
        private readonly ComboBox placeBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox classBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown };

        private bool isChanging;
        /// <summary>What <see cref="extensions"/> and the class proposed were read for.</summary>
        private string readFor;
        /// <summary>The classes of the project's model that extend the target already.</summary>
        private IReadOnlyList<string> extensions = new string[0];
        private string suggestedClass = string.Empty;
        private string preferredClass;

        /// <param name="page">A name and project page: the name becomes that of the element.</param>
        /// <param name="model">Gives the model of the project chosen.</param>
        /// <param name="checkNewClass">What is wrong with the name of a class to create, or null.</param>
        public TargetFields(NameProjectLabelPage page, Func<ModelInfo> model, Func<string, string> checkNewClass)
        {
            this.page = page;
            this.model = model;
            this.checkNewClass = checkNewClass;

            kindBox.Items.AddRange(Kinds);
            kindBox.SelectedIndex = 0;
            placeBox.Items.AddRange(new object[] { "The element itself", "An extension class" });
            placeBox.SelectedIndex = 0;

            page.InsertFieldRow(0, "Element type", true, kindBox);
            page.InsertFieldRow(page.RowAfter(page.TechnicalNameBox), "Form part", true, partBox);
            page.AddFieldRow("Write to", true, placeBox);
            page.AddFieldRow("Extension class", true, classBox);

            Lookups.Attach(page.TechnicalNameBox, new ElementLookupProvider(new ElementSearchEngine(() => MethodOwner.MetadataTypeOf(Kind))));
            Lookups.Attach(partBox, new ElementLookupProvider(new FormPartSearchEngine(() => page.TechnicalName, () => Kind),
                () => Kind == XppElementKind.FormControl ? "Type" : "Table"));

            page.TechnicalNameCheck = name => ElementProblem;
            page.ValidatingFields += (s, e) => CheckFields(e);

            kindBox.SelectedIndexChanged += (s, e) => { partBox.Text = string.Empty; Read(); };
            page.TechnicalNameChanged += (s, e) => Read();
            partBox.TextChanged += (s, e) => Read();
            page.ProjectChanged += (s, e) => Read();
            placeBox.SelectedIndexChanged += (s, e) => ShowClass();
            classBox.TextChanged += (s, e) => ShowClass();
        }

        /// <summary>Raised when what the methods are for, or where they go, is another one.</summary>
        public event EventHandler Changed;

        public XppElementKind Kind => ((KindItem)kindBox.SelectedItem).Kind;

        /// <summary>What the methods are for; null while there is none of that name.</summary>
        public MethodOwner Owner { get; private set; }

        public bool InExtension => placeBox.SelectedIndex == 1;

        public string ClassName => classBox.Text.Trim();

        /// <summary>Whether the extension class is one the model has.</summary>
        public bool IsExistingClass => extensions.Contains(ClassName, StringComparer.OrdinalIgnoreCase);

        /// <summary>What the user started on. Of an extension class, what it extends: the class is then the one proposed.</summary>
        public void Start(MethodSelection selection)
        {
            if (selection == null)
            {
                Read();
                return;
            }

            var target = selection.Target;
            var extended = target.Kind == XppElementKind.Class
                ? ExtensionTarget.OfExtensionClass(MetadataSearch.Read<AxClass>(target.RootName)?.Declaration)
                : null;
            if (extended != null) preferredClass = target.RootName;
            StartMethod = selection.MethodName;

            isChanging = true;
            kindBox.SelectedItem = Kinds.First(x => x.Kind == (extended ?? target).Kind);
            page.TechnicalName = (extended ?? target).RootName;
            partBox.Text = (extended ?? target).PartName;
            isChanging = false;
            Read();
        }

        /// <summary>The method the user started on, or null.</summary>
        public string StartMethod { get; private set; }

        // ================= Reading =================

        private bool IsPart => ExtensionTarget.IsFormPart(Kind);

        private ExtensionTarget Target
        {
            get
            {
                string name = page.TechnicalName.Trim();
                string part = partBox.Text.Trim();
                if (name.Length == 0 || IsPart && part.Length == 0) return null;

                try
                {
                    return IsPart ? ExtensionTarget.OfPart(Kind, name, part) : ExtensionTarget.Of(Kind, name);
                }
                catch (FormatException)
                {
                    return null;
                }
            }
        }

        private void Read()
        {
            if (isChanging) return;

            isChanging = true;
            try
            {
                var target = Target;
                Owner = target == null ? null : MethodOwner.Of(target);

                page.SetFieldRowVisible(partBox, IsPart);
                ChoosePlace();
                if (InExtension) SuggestClass();
            }
            finally
            {
                isChanging = false;
            }
            ShowClass();
        }

        /// <summary>An element of the project's model takes the methods itself, unless told otherwise; another one never does.</summary>
        private void ChoosePlace()
        {
            bool canWrite = Owner != null && model() != null && Owner.IsIn(model());
            if (canWrite != placeBox.Enabled || !canWrite) placeBox.SelectedIndex = canWrite ? 0 : 1;
            if (canWrite && preferredClass != null) placeBox.SelectedIndex = 1;
            placeBox.Enabled = canWrite;

            page.SetFieldHint(placeBox,
                canWrite ? null :
                Owner == null || model() == null ? "An element of another model is extended; yours can have the methods itself." :
                "The element is in another model: it can only be extended.");
        }

        /// <summary>Proposes the class the model has for the same element, else a new one, unless the user typed a name.</summary>
        private void SuggestClass()
        {
            string key = Owner?.Target.Expression + "|" + model()?.Name;
            if (key == readFor) return;
            readFor = key;

            extensions = Owner == null || model() == null ? new string[0] : ExtensionClasses.Find(Owner.Target, model());

            string typed = ClassName;
            string newName = Owner == null || model() == null ? string.Empty : Owner.Target.ClassName(model().Name);
            string suggestion = extensions.FirstOrDefault(x => Is(x, preferredClass)) ?? extensions.FirstOrDefault(x => Is(x, newName))
                ?? extensions.FirstOrDefault() ?? newName;
            preferredClass = null;

            classBox.Items.Clear();
            classBox.Items.AddRange(extensions.Concat(new[] { newName }.Where(x => x.Length > 0 && !IsExtension(x))).ToArray<object>());
            classBox.Text = typed.Length == 0 || typed == suggestedClass ? suggestion : typed;
            suggestedClass = suggestion;
        }

        private bool IsExtension(string className)
        {
            return extensions.Contains(className, StringComparer.OrdinalIgnoreCase);
        }

        // ================= Saying =================

        private void ShowClass()
        {
            if (isChanging) return;

            if (InExtension) SuggestInPlace();
            page.SetFieldRowVisible(classBox, InExtension);

            ShowHint(page.TechnicalNameBox, page.TechnicalName.Trim().Length == 0 ? null : ElementProblem, ElementHint);
            ShowHint(partBox, page.TechnicalName.Trim().Length == 0 || partBox.Text.Trim().Length == 0 ? null : PartProblem,
                Kind == XppElementKind.FormDataField ? "The data source and the field, as in CustTable.CreditMax." : null);
            ShowHint(classBox, Owner == null || ClassName.Length == 0 ? null : ClassProblem, ClassHint);

            Changed?.Invoke(this, EventArgs.Empty);
        }

        private void SuggestInPlace()
        {
            isChanging = true;
            try
            {
                SuggestClass();
            }
            finally
            {
                isChanging = false;
            }
        }

        private void ShowHint(Control field, string problem, string hint)
        {
            if (problem == null) page.SetFieldHint(field, hint);
            else page.SetFieldHint(field, problem, WizardTheme.ErrorForeColor);
        }

        /// <summary>What is said of the method the user started on comes first: it may be why they are here.</summary>
        private string ElementHint
        {
            get
            {
                if (Owner == null) return null;

                var method = StartMethod == null || !InExtension || model() == null
                    ? null : Owner.Methods.FirstOrDefault(x => Is(x.Name, StartMethod));
                string problem = method?.ProblemIn(model());
                return (problem == null ? string.Empty : problem + " ") +
                    (Owner.Model == null ? "An element of the system." : "In model " + Owner.Model.DisplayName + ".");
            }
        }

        private string ClassHint
        {
            get
            {
                if (Owner == null || ClassName.Length == 0) return null;

                string hint = IsExistingClass
                    ? "This class of your model extends " + Owner.Target.DisplayText + " already: the methods are added to it."
                    : "This class will be created.";
                var others = extensions.Where(x => !Is(x, ClassName)).ToList();
                return others.Count == 0 ? hint
                    : hint + (IsExistingClass ? " So do: " : " Your model has others for the same element: ") + string.Join(", ", others) + ".";
            }
        }

        // ================= Checking =================

        /// <summary>What is wrong with the element, or null. Of a part of a form, only what is wrong with the form.</summary>
        private string ElementProblem
        {
            get
            {
                if (Owner == null)
                {
                    string name = page.TechnicalName.Trim();
                    var type = MethodOwner.MetadataTypeOf(Kind);
                    return IsPart && MetadataSearch.Exists(name, type) ? null
                        : "There is no " + (IsPart ? "form" : KindText) + " " + name + ".";
                }
                return model() == null ? null : InExtension ? Owner.ExtensionProblemIn(model()) : Owner.Problem;
            }
        }

        private string PartProblem
        {
            get
            {
                if (!IsPart || Owner != null || ElementProblem != null) return null;

                string part = partBox.Text.Trim();
                if (part.Length == 0) return "Choose the " + KindText.Substring("form ".Length) + " of the form.";
                return Target == null
                    ? "A field is written with its data source, as in CustTable.CreditMax."
                    : "Form " + page.TechnicalName.Trim() + " has no " + KindText.Substring("form ".Length) + " " + part + ".";
            }
        }

        private string KindText => kindBox.SelectedItem.ToString().ToLowerInvariant();

        private string ClassProblem
        {
            get
            {
                if (!InExtension || Owner == null || model() == null) return null;

                string problem = NameRule.Check("Extension class", ClassName, true);
                if (problem != null || IsExistingClass) return problem;
                if (!ClassName.EndsWith(ExtensionClasses.Suffix, StringComparison.OrdinalIgnoreCase))
                    return "The name of an extension class has to end with " + ExtensionClasses.Suffix + ".";

                return checkNewClass(ClassName) ?? (MetadataSearch.Exists(ClassName, typeof(AxClass))
                    ? ClassName + " does not extend " + Owner.Target.DisplayText + ". Enter another name."
                    : null);
            }
        }

        /// <summary>The page checks the name and the project itself; this, the fields added to it.</summary>
        private void CheckFields(FieldValidationEventArgs e)
        {
            if (PartProblem != null) e.Invalid(partBox, PartProblem);
            if (ClassProblem != null) e.Invalid(classBox, ClassProblem);
        }

        private static bool Is(string name, string expected)
        {
            return string.Equals(name, expected, StringComparison.OrdinalIgnoreCase);
        }

        private sealed class KindItem
        {
            private readonly string caption;

            public KindItem(XppElementKind kind, string caption)
            {
                Kind = kind;
                this.caption = caption;
            }

            public XppElementKind Kind { get; }

            public override string ToString()
            {
                return caption;
            }
        }
    }
}
