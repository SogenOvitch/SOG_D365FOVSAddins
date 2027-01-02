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

namespace D365Addins.ExtendMethod
{
    /// <summary>
    /// Writes a Chain of Command method, into an extension class of the project's model or a new one. Without a method,
    /// creates the class alone.
    /// </summary>
    internal sealed class SetupWizard : ElementWizard
    {
        private readonly DesignerTarget _owner;
        /// <summary>Null when only the class is asked for.</summary>
        private readonly DesignerMethod _method;
        private readonly XppMethod _wrapper;
        private readonly TextBox _codeBox;

        /// <summary>The classes of the project's model that extend the target already.</summary>
        private IReadOnlyList<string> _extensions = new string[0];
        private string _suggestedName = string.Empty;

        public SetupWizard(DesignerMethod method)
            : this(method.Owner)
        {
            _method = method;
            _wrapper = ChainOfCommand.Wrap(method.Header);
        }

        public SetupWizard(DesignerTarget owner)
        {
            _owner = owner;
            _codeBox = CodeBox.Create();
        }

        private ExtensionTarget Target => _owner.Target;

        protected override void BuildPages()
        {
            if (_wrapper != null) AddMethodIntro();
            else AddClassIntro();

            AddNamePage("Class name", null, typeof(AxClass), "A class", LabelRows.None);
            NamePage.Caption = "Extension class";
            NamePage.Description = _wrapper != null
                ? "The method " + _wrapper.Name + " of " + Target.DisplayText + " will be extended in this class. Check that it is the right one."
                : "This class will extend " + Target.DisplayText + ".";
            NamePage.TechnicalNameCheck = CheckClassName;

            NamePage.AddRow(TemplateTheme.CreateListHeader("Code", "What will be written.", null, WizardScale.For(NamePage)));
            NamePage.AddRow(_codeBox, SizeType.Percent, 100f);

            NamePage.ProjectChanged += (s, e) => SuggestClass();
            NamePage.TechnicalNameChanged += (s, e) => ShowClass();
            SuggestClass();

            AddReviewPage();
        }

        private void AddMethodIntro()
        {
            AddIntroPage("Extend a method",
                "Use this wizard to run your code before or after a method of another model, with Chain of Command.",
                new[]
                {
                    "A project for the extension class, in a model that references the package of the method",
                },
                new[]
                {
                    "Method that calls the one you extend, in an extension class of your model",
                    "Extension class, unless you have one for the same element",
                },
                new[]
                {
                    "Add your code to the method, before or after the next call",
                });
        }

        private void AddClassIntro()
        {
            AddIntroPage("Create an extension class",
                "Use this wizard to create the class that extends an element of another model, for your own methods or Chain of Command.",
                new[]
                {
                    "A project for the extension class, in a model that references the package of the element",
                },
                new[]
                {
                    "Extension class, without methods",
                },
                new[]
                {
                    "Write your methods in the class, or use " + AddinResources.ExtendMethod + " on a method of the element",
                });
        }

        private string ClassName => NamePage.TechnicalName.Trim();

        private bool IsExtension(string className)
        {
            return _extensions.Contains(className, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Proposes the class the model has for the same element, to add the method to, else a new one, unless the user typed
        /// a name.
        /// </summary>
        private void SuggestClass()
        {
            var model = SelectedProject?.ModelInfo.AxModelInfo;
            if (model == null) return;

            _extensions = ExtensionClasses.Find(Target, model);
            string newName = Target.ClassName(model.Name);
            string suggestion = _wrapper == null || _extensions.Count == 0 || IsExtension(newName) ? newName : _extensions[0];

            if (ClassName.Length == 0 || ClassName == _suggestedName) NamePage.TechnicalName = suggestion;
            _suggestedName = suggestion;
            ShowClass();
        }

        private void ShowClass()
        {
            bool isThere = IsExtension(ClassName);
            string problem = ClassName.Length == 0 || SelectedProject == null ? null : CheckClassName(ClassName);
            string hint = isThere
                ? "This class of your model extends " + Target.DisplayText + " already: the method is added to it."
                : "This class will be created.";

            var others = _extensions.Where(x => !string.Equals(x, ClassName, StringComparison.OrdinalIgnoreCase)).ToList();
            if (others.Count > 0)
            {
                hint += (isThere ? " So do: " : " Your model has others for the same element: ") + string.Join(", ", others) + ".";
            }

            if (problem == null) NamePage.SetFieldHint(NamePage.TechnicalNameBox, hint);
            else NamePage.SetFieldHint(NamePage.TechnicalNameBox, problem, WizardTheme.ErrorForeColor);
            _codeBox.Text = isThere && _wrapper != null
                ? XppWriter.Method(_wrapper)
                : XppWriter.Class(NewClass(Methods));
        }

        /// <summary>The method to write, if any.</summary>
        private IReadOnlyList<XppMethod> Methods => _wrapper == null ? new XppMethod[0] : new[] { _wrapper };

        private XppClass NewClass(IReadOnlyList<XppMethod> methods)
        {
            XppClass extension = ChainOfCommand.ExtensionClass(Target, ClassName);
            extension.Methods = methods;
            return extension;
        }

        private string CheckClassName(string name)
        {
            var model = SelectedProject.ModelInfo.AxModelInfo;
            string problem = _method != null ? _method.ProblemIn(model) : _owner.ProblemIn(model);
            if (problem != null) return problem;

            if (!name.EndsWith(ExtensionClasses.Suffix, StringComparison.OrdinalIgnoreCase))
                return "The name of an extension class has to end with " + ExtensionClasses.Suffix + ".";

            string taken = NameCheck(typeof(AxClass), "A class")(name);
            if (taken != null) return taken;

            var existing = MetadataSearch.Read<AxClass>(name);
            if (existing == null) return null;
            if (!Target.IsExtendedBy(existing.Declaration))
                return existing.Name + " does not extend " + Target.DisplayText + ". Enter another name.";

            if (_wrapper == null) return "Your model has this class already: " + existing.Name + " extends " + Target.DisplayText + ".";

            return existing.Methods.Any(x => string.Equals(x.Name, _wrapper.Name, StringComparison.OrdinalIgnoreCase))
                ? existing.Name + " already extends " + _wrapper.Name + "."
                : null;
        }

        protected override List<Artifact> BuildArtifacts()
        {
            if (_wrapper == null)
            {
                return new List<Artifact> { new XppClassComponent(SelectedProject, "Extension class", NewClass(Methods)) };
            }

            return new List<Artifact>
            {
                new MethodComponent<AxClass>(SelectedProject, "Chain of Command method", ClassName, Methods,
                    create: () => AxClass.Deserialize(MetaModelUtils.CreateReader(AxClassXml.Build(NewClass(new XppMethod[0]))))),
            };
        }
    }
}
