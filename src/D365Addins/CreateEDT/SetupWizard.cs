using Microsoft.Dynamics.AX.Metadata.MetaModel;

using D365Addins.SharedUtils;

using System;
using System.Collections.Generic;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateEDT
{
    internal sealed class SetupWizard : WizardControl
    {
        private NameProjectLabelPage _namePage;
        private EdtPage _edtPage;
        /// <summary>Adds a field of the EDT to the table the wizard was started on; null elsewhere.</summary>
        private DesignerTargetFieldSet<ITableFieldTarget> _tableField;
        private InstallationResultPage _resultPage;

        private EdtSearchEngine _edtSearch;

        protected override void BuildPages()
        {
            _namePage = new NameProjectLabelPage
            {
                ProjectDisplayMember = "Name",
                LabelFileDisplayMember = "LabelFileId",
                DataSource = new LabelDataSource()
            };
            _namePage.SetProjects(MetaModelUtils.Projects);
            _namePage.SelectedProject = MetaModelUtils.PreferredProject;

            if (MetaModelUtils.CurrentTableFieldTarget != null)
            {
                _tableField = new DesignerTargetFieldSet<ITableFieldTarget>(MetaModelUtils.CurrentTableFieldTarget);
                _tableField.InsertUnderProject(_namePage);
            }

            _edtPage = new EdtPage();
            // The page's Technical Name is the first page's, always: it is shown, not edited.
            _edtPage.Entered += (s, e) => _edtPage.TechnicalName = _namePage.TechnicalName;

            // ---- Lookups --------------------------------------------------------
            // Extends: the EDTs of the kind chosen in Type. Enum type: the base enums.
            _edtSearch = new EdtSearchEngine(() => _edtPage.Kind);
            _edtSearch.Prefetch(_edtPage.Kind);
            Lookups.Attach(_edtPage.ExtendsBox, new DataTypeLookupProvider(_edtSearch));
            Lookups.Attach(_edtPage.EnumTypeBox, new EnumLookupProvider(new EnumSearchEngine()));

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

            _resultPage = new InstallationResultPage { Runner = new ComponentInstallationRunner() };
            _resultPage.Entered += (s, e) => RefreshComponents();

            Pages.Add(_namePage);
            Pages.Add(_edtPage);
            Pages.Add(_resultPage);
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

        /// <summary>Build the component list from what the previous pages collected.</summary>
        private void RefreshComponents()
        {
            if (_resultPage.HasStarted) return; // never reset a list that is being (or was) installed

            var project = _namePage.SelectedProject as D365Project;
            var labelFile = _namePage.SelectedLabelFile as D365LabelFile;

            var components = new List<InstallationComponent>
            {
                // Each component knows how to install itself.
                new LabelComponent(project, labelFile, _namePage.LabelId,
                    _namePage.Languages, _namePage.LabelDescription, true),
                new EdtComponent(project, _namePage.TechnicalName, _edtPage.Kind,
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId,
                    _edtPage.Extends, _edtPage.StringSize, _edtPage.EnumType),
            };

            // After the EDT it is typed with.
            if (_tableField != null && _tableField.Add)
            {
                components.Add(_tableField.Target.CreateComponent(project, _namePage.TechnicalName));
            }

            _resultPage.SetComponents(components);
        }
    }
}
