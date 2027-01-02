using D365Addins.SharedUtils;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateEditEnum
{
    /// <summary>
    /// Creates a base enum with its values and their labels, changes one of the project's model, or adds values to one
    /// of another model through an extension. The name on the first page decides which (<see cref="EnumTarget"/>).
    /// </summary>
    internal sealed class SetupWizard : ElementWizard
    {
        private const string NewNameHint = "Start it with your own prefix, if you use one. Or choose an enum that exists, to change it or to add values to it.";

        private EnumPage _enumPage;
        private ValuesPage _valuesPage;

        /// <summary>The enum named on the first page.</summary>
        private EnumTarget _target;

        /// <summary>The enums whose label and values the pages show.</summary>
        private EnumTarget _labelTarget;
        private EnumTarget _valuesTarget;

        protected override void BuildPages()
        {
            AddIntroPage("Create or edit an enum",
                "Use this wizard to create a base enum, to change one of yours, or to add values to one of another model.",
                new[]
                {
                    "A project for the enum, in a model that has a label file",
                },
                new[]
                {
                    "Base enum, created or changed",
                    "Enum extension instead, when the enum is in another model and is extensible",
                    "Labels of the enum and of its values",
                });

            AddNamePage("Enum name", NewNameHint, typeof(AxEnum), "An enum", LabelRows.LabelFile);
            NamePage.TechnicalNameCheck = name => EnumTarget.Of(name, SelectedProject).Problem;
            NamePage.LabelIdFollower.Stop(); // an enum that exists has its label: see ShowLabel
            Lookups.Attach(NamePage.TechnicalNameBox, new ElementLookupProvider(new ElementSearchEngine(typeof(AxEnum))));

            _enumPage = new EnumPage(NamePage.LabelFields);
            _enumPage.Entered += (s, e) => ShowEnum();
            Pages.Add(_enumPage);

            _valuesPage = new ValuesPage(Labels, LabelLookup());
            _valuesPage.Entered += (s, e) => ShowValues();
            Pages.Add(_valuesPage);

            AddReviewPage();

            NamePage.TechnicalNameChanged += (s, e) => Retarget();
            NamePage.ProjectChanged += (s, e) => Retarget();
            if (MetaModelUtils.CurrentEnumName != null) NamePage.TechnicalName = MetaModelUtils.CurrentEnumName;
            Retarget();
        }

        /// <summary>Says what the name leads to, and leaves the page of the enum out when it is not the project's.</summary>
        private void Retarget()
        {
            _target = EnumTarget.Of(NamePage.TechnicalName, SelectedProject);
            if (_target.Problem == null) NamePage.SetFieldHint(NamePage.TechnicalNameBox, HintOf(_target));
            else NamePage.SetFieldHint(NamePage.TechnicalNameBox, _target.Problem, WizardTheme.ErrorForeColor);

            bool isExtended = _target.Action == EnumAction.Extend;
            if (isExtended == Pages.Contains(_enumPage))
            {
                if (isExtended) RemovePage(_enumPage);
                else InsertPageBefore(_valuesPage, _enumPage);
            }
        }

        private static string HintOf(EnumTarget target)
        {
            switch (target.Action)
            {
                case EnumAction.Change:
                    return "This enum is in the project's model: you can change its label and its values.";
                case EnumAction.Extend:
                    return "This enum is in model " + target.ModelName + ". The values you add go into the extension " +
                        target.ExtensionName + (target.ExtensionExists ? "." : ", which will be created.");
                default:
                    return NewNameHint;
            }
        }

        /// <summary>Whether another enum than before is there to show. Between two new ones, what was typed is kept.</summary>
        private static bool IsAnother(EnumTarget target, EnumTarget before)
        {
            if (before == null) return true;
            return (target.Enum != null || before.Enum != null) &&
                (target.Name != before.Name || target.ExtensionName != before.ExtensionName);
        }

        private void ShowEnum()
        {
            if (_target.Action == EnumAction.Change) _enumPage.ShowExtensible(_target.Enum.IsExtensible);
            else _enumPage.OfferExtensible();

            string label = _target.Enum?.Label ?? string.Empty;
            if (IsAnother(_target, _labelTarget))
            {
                bool isReference = LabelFieldSet.IsReference(label);
                NamePage.LabelId = isReference ? label : _target.Name;

                // A text that is no label becomes one.
                var primary = NamePage.Languages.FirstOrDefault(x => x.Language == NameProjectLabelPage.PrimaryLanguage);
                if (primary != null && !isReference && label.Length > 0) primary.LabelText = label;
            }
            else if (NamePage.LabelId == _labelTarget.Name)
            {
                NamePage.LabelId = _target.Name;
            }
            _labelTarget = _target;
        }

        private void ShowValues()
        {
            _valuesPage.Description = _target.Action == EnumAction.Extend
                ? "Add values to " + _target.Name + ". Those in grey belong to other elements and are not changed."
                : "Enter the values of " + _target.Name + ".";
            RefreshHeader();

            _valuesPage.UseLabels(SelectedProject, SelectedLabelFile);
            if (IsAnother(_target, _valuesTarget)) _valuesPage.SetValues(_target.Values);
            _valuesTarget = _target;

            bool isExtensible = _target.Enum?.IsExtensible ?? _enumPage.IsExtensible;
            _valuesPage.Show(_target.Name, _target.Action == EnumAction.Extend ? null : NamePage.LabelId, !isExtensible);
        }

        protected override List<Artifact> BuildArtifacts()
        {
            var artifacts = new List<Artifact>();
            if (_target.Action != EnumAction.Extend) artifacts.Add(Label());
            artifacts.AddRange(_valuesPage.NewLabels(NamePage.LabelDescription));

            var values = _valuesPage.Values.ToList();
            var removed = _valuesPage.RemovedNames.ToList();
            artifacts.Add(_target.Action == EnumAction.Extend
                ? (Artifact)new EnumExtensionComponent(SelectedProject, _target.ExtensionName, values, removed)
                : new EnumComponent(SelectedProject, _target.Name, LabelReference(), _enumPage.IsExtensible, values, removed));

            return artifacts;
        }
    }
}
