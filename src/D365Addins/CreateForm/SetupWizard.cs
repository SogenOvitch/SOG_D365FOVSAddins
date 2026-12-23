using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using D365Addins.SharedUtils;

using System;
using System.Collections.Generic;
using System.IO;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateForm
{
    internal sealed class SetupWizard : WizardControl
    {
        private NameProjectLabelPage _namePage;
        /// <summary>
        /// The Create table block, composed onto the first page from here rather than built
        /// into it - the page stays a plain name/project/label page for everyone else.
        /// </summary>
        private OptionalTableFieldSet _nameTable;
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

            // Row 0 is the page's Technical Name, so the block goes straight under it.
            _nameTable = new OptionalTableFieldSet(WizardKit.Templates.TableType.Regular);
            _nameTable.InsertInto(_namePage, 1);
            // And its name trails the Technical Name above it, exactly as Label Id does.
            _nameTable.FollowTableName(_namePage.TechnicalNameBox);

            if (MetaModelUtils.CurrentMenuItemTarget != null)
            {
                _menuItemTarget = new DesignerTargetFieldSet<IMenuItemTarget>(MetaModelUtils.CurrentMenuItemTarget);
                _menuItemTarget.InsertUnderProject(_namePage);
            }

            _resultPage = new InstallationResultPage { Runner = new ComponentInstallationRunner() };
            _resultPage.Entered += (s, e) => RefreshComponents();

            Pages.Add(_namePage);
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
                    _namePage.LanguagesWithConcat(suffix: " (read)"), _namePage.LabelDescription),
                new LabelComponent(project, labelFile, _namePage.LabelId + "Maintain",
                    _namePage.LanguagesWithConcat(suffix: " (delete)"), _namePage.LabelDescription, true),
            };

            if (_nameTable.CreateTable == true)
            {
                components.Add(new TableComponent(project, _nameTable.TableName, _nameTable.TableType,
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId));
            }

            components.AddRange(new List<InstallationComponent>
            {
                new FormComponent(project,
                    _namePage.TechnicalName,
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId,
                    _nameTable.CreateTable == true ? _nameTable.TableName : null),
                new MenuItemDisplayComponent(project, _namePage.TechnicalName,
                    MenuItemObjectType.Form, _namePage.TechnicalName,
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId),
                new PriviledgeComponent(project, _namePage.TechnicalName + "View", _namePage.TechnicalName,
                    EntryPointType.MenuItemDisplay, AccessGrant.ConstructGrantRead(),
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId + "View"),
                new PriviledgeComponent(project, _namePage.TechnicalName + "Maintain", _namePage.TechnicalName,
                    EntryPointType.MenuItemDisplay, AccessGrant.ConstructGrantDelete(),
                    "@" + labelFile.LabelFileId + ":" + _namePage.LabelId + "Maintain"),
            });

            // After the menu item it points to.
            if (_menuItemTarget != null && _menuItemTarget.Add)
            {
                components.Add(_menuItemTarget.Target.CreateComponent(project, _namePage.TechnicalName, MenuItemType.Display));
            }

            _resultPage.SetComponents(components);
        }
    }
}
