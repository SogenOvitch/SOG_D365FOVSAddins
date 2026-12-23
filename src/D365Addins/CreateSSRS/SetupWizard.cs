using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using D365Addins.SharedUtils;

using System;
using System.Collections.Generic;
using System.IO;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateSSRS
{
    internal sealed class SetupWizard : WizardControl
    {
        private NameProjectLabelPage _namePage;
        private DataContractPage _contractPage;
        private DataProviderPage _providerPage;
        private ClassPage _controllerPage;
        /// <summary>Refers to the menu item where the wizard was started: a button on a form control, an element in a menu; null elsewhere.</summary>
        private DesignerTargetFieldSet<IMenuItemTarget> _menuItemTarget;
        private InstallationResultPage _resultPage;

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

            if (MetaModelUtils.CurrentMenuItemTarget != null)
            {
                _menuItemTarget = new DesignerTargetFieldSet<IMenuItemTarget>(MetaModelUtils.CurrentMenuItemTarget);
                _menuItemTarget.InsertUnderProject(_namePage);
            }

            _contractPage = new DataContractPage();
            _contractPage.Entered += (s, e) => _contractPage.SuggestClassName(_namePage.TechnicalName, "Contract");

            _providerPage = new DataProviderPage();
            _providerPage.Entered += (s, e) =>
            {
                _providerPage.SuggestClassName(_namePage.TechnicalName, "DP");
                _providerPage.SuggestTableName(_namePage.TechnicalName, "Tmp");
            };

            _controllerPage = new ClassPage()
            {
                Caption = "Controller",
                Description = "Name of the controller class for the report"
            };
            _controllerPage.Entered += (s, e) => _controllerPage.SuggestClassName(_namePage.TechnicalName, "Controller");

            // ---- Lookups --------------------------------------------------------
            // Type columns: data types on the contract, tables on the provider.
            Lookups.Attach(_contractPage.Grid, _contractPage.TypeColumn,
                           new DataTypeLookupProvider(new DataTypeSearchEngine()));
            Lookups.Attach(_providerPage.Grid, _providerPage.TypeColumn,
                           new TableLookupProvider(new TableSearchEngine()));

            // ---- Validation -----------------------------------------------------
            // Type columns: what was typed has to exist, within what the lookup of the column offers.
            _contractPage.Leaving += (s, e) => MetaModelUtils.CheckTypes(e, _contractPage, MetaModelUtils.IsDataType,
                                                          "a base type, an extended data type or a base enum");
            _providerPage.Leaving += (s, e) => MetaModelUtils.CheckTypes(e, _providerPage, MetaModelUtils.IsTable, "a table");

            _resultPage = new InstallationResultPage { Runner = new ComponentInstallationRunner() };
            _resultPage.Entered += (s, e) => RefreshComponents();

            Pages.Add(_namePage);
            Pages.Add(_contractPage);
            Pages.Add(_providerPage);
            Pages.Add(_controllerPage);
            Pages.Add(_resultPage);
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
                    _namePage.Languages, _namePage.LabelDescription),
                new LabelComponent(project, labelFile, _namePage.LabelId + "View",
                    _namePage.LanguagesWithConcat(suffix: " (read)"), _namePage.LabelDescription, true),
                new DataContractComponent(project,
                    _contractPage.TechnicalName, _contractPage.Properties),
                new DataProviderComponent(project, _providerPage.TechnicalName,
                    _contractPage.TechnicalName, _providerPage.Properties),
                new SSRSReportComponent(project, _namePage.TechnicalName,
                    _providerPage.TechnicalName, _providerPage.Properties, _contractPage.Properties),
                new SSRSControllerComponent(project,
                    _controllerPage.TechnicalName, _namePage.TechnicalName,
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId),
                new MenuItemOutputComponent(project, _namePage.TechnicalName,
                    MenuItemObjectType.Class, _controllerPage.TechnicalName,
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId),
                new PriviledgeComponent(project, _namePage.TechnicalName + "View", _namePage.TechnicalName,
                    EntryPointType.MenuItemOutput, AccessGrant.ConstructGrantRead(),
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId + "View"),
            };

            if (_providerPage.CreateTable == true)
            {
                components.Insert(3, new TableComponent(project, _providerPage.TableName,
                    _providerPage.TableType, "@" + labelFile.LabelFileId + ":" + _namePage.LabelId));
            }

            // After the menu item it points to.
            if (_menuItemTarget != null && _menuItemTarget.Add)
            {
                components.Add(_menuItemTarget.Target.CreateComponent(project, _namePage.TechnicalName, MenuItemType.Output));
            }

            _resultPage.SetComponents(components);
        }
    }
}
