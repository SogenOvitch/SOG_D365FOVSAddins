using Microsoft.Dynamics.AX.Metadata.MetaModel;

using D365Addins.SharedUtils;

using System;
using System.Collections.Generic;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateEDT
{
    internal sealed class SetupWizard : ElementWizard
    {
        private EdtPage _edtPage;
        /// <summary>Adds a field of the EDT to the table the wizard was started on; null elsewhere.</summary>
        private DesignerTargetFieldSet<ITableFieldTarget> _tableField;

        private EdtSearchEngine _edtSearch;

        protected override void BuildPages()
        {
            AddIntroPage("Create extended data type",
                "Use this wizard to create an extended data type, based on another one or on a base enum if need be.",
                new[]
                {
                    "A project for the extended data type, in a model that has a label file",
                },
                new[]
                {
                    "Label of the extended data type",
                    "Extended data type",
                    "Field of that type, when the wizard is started from a table (optional)",
                },
                new[]
                {
                    "Set the other properties, such as the help text or the table reference",
                });

            AddNamePage("EDT name", "Start it with your own prefix, if you use one.", typeof(AxEdt), "An extended data type");

            if (MetaModelUtils.CurrentTableFieldTarget != null)
            {
                _tableField = new DesignerTargetFieldSet<ITableFieldTarget>(MetaModelUtils.CurrentTableFieldTarget);
                _tableField.InsertUnderProject(NamePage);
            }

            _edtPage = new EdtPage();
            // The page's Technical Name is the first page's, always: it is shown, not edited.
            _edtPage.Entered += (s, e) => _edtPage.TechnicalName = NamePage.TechnicalName;

            // ---- Lookups --------------------------------------------------------
            // Extends: the EDTs of the kind chosen in Type. Enum type: the base enums.
            _edtSearch = new EdtSearchEngine(() => _edtPage.Kind);
            _edtSearch.Prefetch(_edtPage.Kind);
            Lookups.Attach(_edtPage.ExtendsBox, new DataTypeLookupProvider(_edtSearch));
            Lookups.Attach(_edtPage.EnumTypeBox, new ElementLookupProvider(new ElementSearchEngine(typeof(AxEnum))));

            // ---- String size and Enum type taken from Extends -------------------
            _edtPage.KindChanged += (s, e) =>
            {
                _edtSearch.Prefetch(_edtPage.Kind);
                RefreshFromExtends();
            };
            _edtPage.ExtendsChanged += (s, e) => RefreshFromExtends();

            // ---- Validation -----------------------------------------------------
            // What was typed has to exist, and Extends has to be of the same kind.
            _edtPage.ValidatingFields += (s, e) => CheckEdtPage(e);

            Pages.Add(_edtPage);
            AddReviewPage();
        }

        /// <summary>
        /// While Extends names an EDT of the kind, the field of the kind shows what the EDT gets from it, and is
        /// disabled: the size a String EDT inherits, the base enum of an Enum EDT. Anything else gives the field back.
        /// </summary>
        private void RefreshFromExtends()
        {
            int? stringSize = _edtPage.Kind == EdtKind.String ? ExtendedDataTypes.StringSizeOf(_edtPage.Extends) : null;

            if (stringSize.HasValue)
            {
                _edtPage.TakeStringSizeFromExtends(stringSize.Value);
            }
            else
            {
                _edtPage.ReleaseStringSize();
            }

            string enumType = _edtPage.Kind == EdtKind.Enum ? ExtendedDataTypes.EnumTypeOf(_edtPage.Extends) : null;

            if (enumType != null)
            {
                _edtPage.TakeEnumTypeFromExtends(enumType);
            }
            else
            {
                _edtPage.ReleaseEnumType();
            }
        }

        /// <summary>Extends and Enum type against the metadata, after the page's own checks (required fields).</summary>
        private void CheckEdtPage(FieldValidationEventArgs e)
        {
            EdtKind kind = _edtPage.Kind;
            string kindText = ExtendedDataTypes.DisplayText(kind);
            string extends = _edtPage.Extends;

            if (extends.Length > 0)
            {
                AxEdt baseEdt = ExtendedDataTypes.Read(extends);
                EdtKind? baseKind = ExtendedDataTypes.KindOf(baseEdt);

                if (string.Equals(extends, _edtPage.TechnicalName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    e.Invalid(_edtPage.ExtendsBox, "An extended data type cannot extend itself.");
                }
                else if (baseEdt == null)
                {
                    e.Invalid(_edtPage.ExtendsBox, "Extends \"" + extends + "\" is not an extended data type.");
                }
                else if (baseKind != kind)
                {
                    e.Invalid(_edtPage.ExtendsBox, baseEdt.Name + " is an " +
                        (baseKind.HasValue ? ExtendedDataTypes.DisplayText(baseKind.Value) : baseEdt.GetType().Name) +
                        ": an " + kindText + " can only extend an " + kindText + ".");
                }
            }

            // When it comes from Extends, the base enum was read from the metadata and needs no check.
            string enumType = _edtPage.EnumType;
            if (kind == EdtKind.Enum && enumType.Length > 0 && !_edtPage.EnumTypeFromExtends &&
                !MetadataSearch.Exists(enumType, typeof(AxEnum)))
            {
                e.Invalid(_edtPage.EnumTypeBox, "Enum type \"" + enumType + "\" is not a base enum.");
            }
        }

        protected override List<Artifact> BuildArtifacts()
        {
            var artifacts = new List<Artifact>
            {
                // Each one knows how to generate itself.
                Label(),
                new EdtComponent(SelectedProject, NamePage.TechnicalName, _edtPage.Kind, LabelReference(),
                    _edtPage.Extends, _edtPage.StringSize, _edtPage.EnumType),
            };

            // After the EDT it is typed with.
            if (_tableField != null && _tableField.Add)
            {
                artifacts.Add(_tableField.Target.CreateComponent(SelectedProject, NamePage.TechnicalName));
            }

            return artifacts;
        }
    }
}
