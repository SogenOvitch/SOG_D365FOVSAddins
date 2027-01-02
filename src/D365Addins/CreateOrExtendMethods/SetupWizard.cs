using D365Addins.SharedUtils;

using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateOrExtendMethods
{
    /// <summary>
    /// Writes methods for an element or a part of a form, into the element itself or into an extension class of it: overrides
    /// or Chain of Command of the methods it has, those of the catalog (<see cref="MethodTemplates"/>), and parm methods.
    /// </summary>
    internal sealed class SetupWizard : ElementWizard
    {
        private readonly MethodSelection _start;

        private TargetFields _target;
        private ExistingMethodsPage _existingPage;
        private TemplatesPage _templatesPage;
        private ParmMethodsPage _parmPage;
        private CodePage _codePage;

        /// <summary>What the pages after the first one were filled for.</summary>
        private string _shownFor;
        /// <summary>The methods of the extension class chosen, when it exists.</summary>
        private HashSet<string> _classMethods = new HashSet<string>();

        /// <param name="start">What the user started on; null for nothing.</param>
        public SetupWizard(MethodSelection start)
        {
            _start = start;
        }

        private ModelInfo Model => SelectedProject?.ModelInfo.AxModelInfo;

        protected override void BuildPages()
        {
            AddIntroPage("Create or extend methods",
                "Use this wizard to extend the methods of an element with Chain of Command, and to add new ones.",
                new[]
                {
                    "The element: a class, a table, a view, a map, a data entity, a form, or a part of a form",
                    "A project for the methods, in a model that references the package of the element",
                },
                new[]
                {
                    "Chain of Command methods, or overrides in the element itself when it is in your model",
                    "New methods: find, exist, findRecId, construct and main, and a parm method for each property you enter",
                    "Extension class, unless you have one for the same element",
                },
                new[]
                {
                    "Add your code to the methods, before or after the next or super call",
                });

            AddNamePage("Element name", null, typeof(AxClass), "An element", LabelRows.None);
            NamePage.Caption = "Element";
            NamePage.Description = "Choose what the methods are for, and where to write them.";
            _target = new TargetFields(NamePage, () => Model, NameCheck(typeof(AxClass), "A class"));

            _existingPage = new ExistingMethodsPage();
            _templatesPage = new TemplatesPage();
            _parmPage = new ParmMethodsPage();
            Lookups.Attach(_parmPage.Grid, _parmPage.TypeColumn, new DataTypeLookupProvider(new DataTypeSearchEngine()));
            _codePage = new CodePage();
            _codePage.Entered += (s, e) => ShowCode();

            Pages.Add(_existingPage);
            Pages.Add(_templatesPage);
            Pages.Add(_parmPage);
            Pages.Add(_codePage);
            AddReviewPage();

            NamePage.Leaving += (s, e) => { if (!e.Cancel && e.Direction == WizardNavigationDirection.Next) FillPages(); };
            _target.Changed += (s, e) => ChoosePages();
            _target.Start(_start);
        }

        // ================= Pages =================

        /// <summary>Leaves out the pages that are of no use for the element.</summary>
        private void ChoosePages()
        {
            bool hasTemplates = _target.Owner == null
                ? MethodTemplates.For(_target.Kind).Count > 0
                : _target.Owner.Templates(_target.InExtension).Count > 0;

            SetPage(_parmPage, MethodOwner.DeclaresVariables(_target.Kind, _target.InExtension), _codePage);
            SetPage(_templatesPage, hasTemplates, Pages.Contains(_parmPage) ? _parmPage : (WizardPage)_codePage);
        }

        private void SetPage(WizardPage page, bool isShown, WizardPage next)
        {
            if (isShown == Pages.Contains(page)) return;

            if (isShown) InsertPageBefore(next, page);
            else RemovePage(page);
        }

        /// <summary>Shows the methods of the element chosen. Coming back to the same one keeps what was ticked and entered.</summary>
        private void FillPages()
        {
            var owner = _target.Owner;
            if (owner == null || Model == null) return;

            string key = string.Join("|", owner.Target.Expression, Model.Name, _target.InExtension ? _target.ClassName : string.Empty);
            if (key == _shownFor) return;
            _shownFor = key;

            var extensionClass = _target.InExtension ? DesignerFile.ReadAsOpen<AxClass>(_target.ClassName) : null;
            _classMethods = new HashSet<string>(extensionClass?.Methods.Select(x => x.Name) ?? new string[0], StringComparer.OrdinalIgnoreCase);

            _existingPage.Show(owner, _target.InExtension, ProblemOf, _target.StartMethod);
            _templatesPage.Clear();
            _parmPage.Clear();
            if (Pages.Contains(_templatesPage)) _templatesPage.Show(owner, _target.InExtension, ProblemOfNew);
            if (Pages.Contains(_parmPage)) _parmPage.Show(owner, ProblemOfNew);
        }

        /// <summary>Why a method the element has, or can have, cannot be extended or overridden; or null.</summary>
        private string ProblemOf(ExtendableMethod method)
        {
            if (!_target.InExtension)
                return method.IsOwn ? _target.Owner.Target.Name + " has this method already." : method.OverrideProblemIn(Model);

            return _classMethods.Contains(method.Name)
                ? _target.ClassName + " extends this method already."
                : method.ProblemIn(Model);
        }

        /// <summary>Why a method of that name cannot be added, or null.</summary>
        private string ProblemOfNew(string name)
        {
            return _target.Owner.Has(name) ? _target.Owner.Target.Name + " has a method " + name + " already."
                : _classMethods.Contains(name) ? _target.ClassName + " has a method " + name + " already."
                : null;
        }

        // ================= What to write =================

        private IReadOnlyList<XppMember> Members => Pages.Contains(_parmPage) ? _parmPage.Members.ToList() : new List<XppMember>();

        private IReadOnlyList<XppField> Variables => Members.Select(x => x.Field).ToList();

        private IReadOnlyList<XppMethod> Methods
        {
            get
            {
                var methods = _existingPage.Methods.Select(_target.InExtension ? ChainOfCommand.Wrap : (Func<XppMethodHeader, XppMethod>)D365KnowledgeBase.XppTemplate.Methods.Override);
                if (Pages.Contains(_templatesPage)) methods = methods.Concat(_templatesPage.Methods);
                return methods.Concat(Members.Select(x => ParmMethods.For(x, _parmPage.Options))).ToList();
            }
        }

        /// <summary>Whether there is an extension class to create.</summary>
        private bool IsNewClass => _target.InExtension && !_target.IsExistingClass;

        private void ShowCode()
        {
            var methods = Methods;
            string place = _target.InExtension ? _target.ClassName : _target.Owner.Target.DisplayText;
            string code;
            if (IsNewClass)
            {
                var extension = NewClass();
                extension.Fields = Variables;
                extension.Methods = methods;
                code = XppWriter.Class(extension);
            }
            else
            {
                code = string.Join(Environment.NewLine + Environment.NewLine,
                    new[] { XppWriter.Fields(Variables) }.Concat(methods.Select(x => XppWriter.Method(x)))
                        .Select(x => x.Trim('\r', '\n')).Where(x => x.Length > 0));
            }

            _codePage.Show(
                IsNewClass && methods.Count == 0 ? "Class " + place + " will be created, without methods. Go back to add some." :
                IsNewClass ? "Class " + place + " will be created." :
                "This will be added to " + place + ".",
                code,
                IsNewClass || methods.Count > 0 ? null : "There is nothing to write: go back, and tick or enter at least one method.");
        }

        private XppClass NewClass()
        {
            return ChainOfCommand.ExtensionClass(_target.Owner.Target, _target.ClassName);
        }

        protected override List<Artifact> BuildArtifacts()
        {
            var methods = Methods;
            if (!_target.InExtension) return new List<Artifact> { _target.Owner.Component(SelectedProject, "Methods", methods, Variables) };
            if (methods.Count == 0) return new List<Artifact> { new XppClassComponent(SelectedProject, "Extension class", NewClass()) };

            return new List<Artifact>
            {
                new MethodComponent<AxClass>(SelectedProject, IsNewClass ? "Extension class" : "Methods", _target.ClassName, methods, Variables,
                    create: () => AxClass.Deserialize(MetaModelUtils.CreateReader(AxClassXml.Build(NewClass())))),
            };
        }
    }
}
