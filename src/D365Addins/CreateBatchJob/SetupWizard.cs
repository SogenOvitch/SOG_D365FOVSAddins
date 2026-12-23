using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using D365Addins.SharedUtils;

using System;
using System.Collections.Generic;
using System.IO;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateBatchJob
{
    internal sealed class SetupWizard : WizardControl
    {
        private NameProjectLabelPage _namePage;
        private ClassPage _contractPage;
        private ClassPage _servicePage;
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

            _contractPage = new ClassPage()
            {
                Caption = "Contract",
                Description = "Name of the contract class for the report"
            };
            _contractPage.Entered += (s, e) => _contractPage.SuggestClassName(_namePage.TechnicalName, "Contract");

            _servicePage = new ClassPage()
            {
                Caption = "Service",
                Description = "Name of the service class for the report"
            };
            _servicePage.Entered += (s, e) => _servicePage.SuggestClassName(_namePage.TechnicalName, "Service");

            _controllerPage = new ClassPage()
            {
                Caption = "Controller",
                Description = "Name of the controller class for the report"
            };
            _controllerPage.Entered += (s, e) => _controllerPage.SuggestClassName(_namePage.TechnicalName, "Controller");

            _resultPage = new InstallationResultPage { Runner = new ComponentInstallationRunner() };
            _resultPage.Entered += (s, e) => RefreshComponents();

            Pages.Add(_namePage);
            Pages.Add(_contractPage);
            Pages.Add(_servicePage);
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
                new LabelComponent(project, labelFile, _namePage.LabelId + "Maintain",
                    _namePage.LanguagesWithConcat(suffix: " (delete)"), _namePage.LabelDescription, true),
                new EmptyDataContractComponent(project,
                    _contractPage.TechnicalName),
                new EmptyServiceComponent(project, _servicePage.TechnicalName,
                    _contractPage.TechnicalName),
                new EmptyControllerComponent(project,
                    _controllerPage.TechnicalName, _contractPage.TechnicalName, _servicePage.TechnicalName,
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId),
                new MenuItemActionComponent(project, _namePage.TechnicalName,
                    MenuItemObjectType.Class, _controllerPage.TechnicalName,
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId),
                new PriviledgeComponent(project, _namePage.TechnicalName + "Maintain", _namePage.TechnicalName,
                    EntryPointType.MenuItemAction, AccessGrant.ConstructGrantDelete(),
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId + "Maintain"),
            };

            // After the menu item it points to.
            if (_menuItemTarget != null && _menuItemTarget.Add)
            {
                components.Add(_menuItemTarget.Target.CreateComponent(project, _namePage.TechnicalName, MenuItemType.Action));
            }

            _resultPage.SetComponents(components);
        }
    }
}
