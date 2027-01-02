using D365Addins.SharedUtils;

using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateMethods
{
    /// <summary>
    /// Adds methods that are always written the same way to a class, a table or a form of the project's model: those of
    /// the catalog (<see cref="MethodTemplates"/>), and parm methods.
    /// </summary>
    internal sealed class SetupWizard : ElementWizard
    {
        internal static readonly IReadOnlyList<XppElementKind> Kinds = new[] { XppElementKind.Class, XppElementKind.Table, XppElementKind.Form };

        private readonly XppElementKind _firstKind;
        private readonly string _firstName;

        private ComboBox _kindBox;
        private TemplatesPage _templatesPage;
        private ParmMethodsPage _parmPage;

        /// <summary>The element named on the first page; null while there is none.</summary>
        private MethodOwner _owner;

        public SetupWizard(XppElementKind kind, string elementName)
        {
            _firstKind = kind;
            _firstName = elementName ?? string.Empty;
        }

        private XppElementKind Kind => (XppElementKind)_kindBox.SelectedItem;

        protected override void BuildPages()
        {
            AddIntroPage("Create methods",
                "Use this wizard to add methods that are always written the same way to a class, a table or a form.",
                new[]
                {
                    "The class, the table or the form, in the model of one of your projects",
                },
                new[]
                {
                    "On a table: find, exist and findRecId, with the fields of the index you choose",
                    "On a class: construct and main",
                    "On a class or a form: a variable and its parm method for each property you enter",
                });

            _kindBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (XppElementKind kind in Kinds) _kindBox.Items.Add(kind);
            _kindBox.SelectedItem = _firstKind;

            AddNamePage("Element name", null, typeof(AxClass), "An element", LabelRows.None);
            NamePage.Caption = "Element";
            NamePage.Description = "Choose what the methods are added to.";
            NamePage.TechnicalNameCheck = CheckElement;
            NamePage.InsertFieldRow(0, "Element type", true, _kindBox);
            NamePage.TechnicalName = _firstName;

            _templatesPage = new TemplatesPage();
            _templatesPage.Entered += (s, e) => _templatesPage.Show(_owner);
            Pages.Add(_templatesPage);

            _parmPage = new ParmMethodsPage();
            _parmPage.Entered += (s, e) => _parmPage.Show(_owner, isOnlyPage: !_templatesPage.Methods.Any());
            Lookups.Attach(_parmPage.Grid, _parmPage.TypeColumn, new DataTypeLookupProvider(new DataTypeSearchEngine()));
            Pages.Add(_parmPage);

            AddReviewPage();

            _kindBox.SelectedIndexChanged += (s, e) => ShowElement();
            NamePage.TechnicalNameChanged += (s, e) => ShowElement();
            NamePage.ProjectChanged += (s, e) => ShowElement();
            ShowElement();
        }

        private string CheckElement(string name)
        {
            var owner = MethodOwner.Of(Kind, name);
            return owner == null
                ? "There is no " + Kind.ToString().ToLowerInvariant() + " " + name + "."
                : owner.ProblemIn(SelectedProject.ModelInfo.AxModelInfo);
        }

        /// <summary>Reads the element named, says what is wrong with it, and leaves out the page that is of no use for it.</summary>
        private void ShowElement()
        {
            string name = NamePage.TechnicalName.Trim();
            _owner = MethodOwner.Of(Kind, name);

            string problem = name.Length == 0 || SelectedProject == null ? null : CheckElement(name);
            if (problem == null) NamePage.SetFieldHint(NamePage.TechnicalNameBox, "It has to be in the model of the project.");
            else NamePage.SetFieldHint(NamePage.TechnicalNameBox, problem, WizardTheme.ErrorForeColor);

            bool hasTemplates = _owner == null ? MethodTemplates.For(Kind).Count > 0 : _owner.Templates.Count > 0;
            bool hasParms = _owner?.DeclaresVariables ?? Kind != XppElementKind.Table;
            if (!hasTemplates) _templatesPage.Clear();

            // One of the two is always there, next to the review page.
            SetPage(_parmPage, hasParms);
            SetPage(_templatesPage, hasTemplates);
            _templatesPage.IsRequired = !hasParms;
        }

        private void SetPage(WizardPage page, bool isShown)
        {
            if (isShown == Pages.Contains(page)) return;

            if (isShown) InsertPageBefore(page == _templatesPage && Pages.Contains(_parmPage) ? _parmPage : (WizardPage)ReviewPage, page);
            else RemovePage(page);
        }

        protected override List<Artifact> BuildArtifacts()
        {
            var artifacts = new List<Artifact>();

            var methods = Pages.Contains(_templatesPage) ? _templatesPage.Methods.ToList() : new List<XppMethod>();
            if (methods.Count > 0) artifacts.Add(_owner.Component(SelectedProject, "Methods", methods));

            var members = Pages.Contains(_parmPage) ? _parmPage.Members.ToList() : new List<XppMember>();
            if (members.Count > 0)
            {
                artifacts.Add(_owner.Component(SelectedProject, "Parm methods",
                    members.Select(x => ParmMethods.For(x, _parmPage.Options)).ToList(), members.Select(x => x.Field).ToList()));
            }
            return artifacts;
        }
    }
}
