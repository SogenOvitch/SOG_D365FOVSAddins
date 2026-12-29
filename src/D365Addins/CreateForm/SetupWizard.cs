using D365Addins.SharedUtils;

using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;

using WizardKit.Templates;

namespace D365Addins.CreateForm
{
    internal sealed class SetupWizard : ElementWizard
    {
        /// <summary>
        /// The Create table block, composed onto the first page from here rather than built
        /// into it - the page stays a plain name/project/label page for everyone else.
        /// </summary>
        private OptionalTableFieldSet _nameTable;
        private MenuItemFieldSet _menuItem;
        /// <summary>Refers to the menu item where the wizard was started: a button on a form control, an element in a menu; null elsewhere.</summary>
        private DesignerTargetFieldSet<IMenuItemTarget> _menuItemTarget;

        protected override void BuildPages()
        {
            AddIntroPage("Create form",
                "Use this wizard to start a form, with its menu item and its security.",
                new[]
                {
                    "A project for the form, in a model that has a label file",
                },
                new[]
                {
                    "Labels of the form and of its privileges",
                    "Table, which becomes the data source of the form (optional)",
                    "Form",
                    "Display menu item, and the security privileges to view and to maintain",
                },
                new[]
                {
                    "Add the fields of the table, if you created one",
                    "Choose a pattern for the form, and design it",
                });

            AddNamePage("Form name",
                "Start it with your own prefix, if you use one. The names of all generated artifacts will start with it.",
                typeof(AxForm), "A form");

            // Straight under the form's name, which the table's trails exactly as Label ID does.
            _nameTable = new OptionalTableFieldSet(WizardKit.Templates.TableType.Regular)
            {
                TableNameCheck = NameCheck(typeof(AxTable), "A table"),
            };
            _nameTable.InsertInto(NamePage, NamePage.RowAfter(NamePage.TechnicalNameBox));
            _nameTable.FollowTableName(NamePage.TechnicalNameBox);

            if (MetaModelUtils.CurrentMenuItemTarget != null)
            {
                _menuItemTarget = new DesignerTargetFieldSet<IMenuItemTarget>(MetaModelUtils.CurrentMenuItemTarget);
                _menuItemTarget.InsertUnderProject(NamePage);
            }

            _menuItem = new MenuItemFieldSet(
                new PrivilegeField("View", "View privilege name", "Users will need this privilege to open the form and read its data."),
                new PrivilegeField("Maintain", "Maintain privilege name", "Users will need this privilege to create, change and delete its data."))
            {
                MenuItemHint = "Users will open the form from this display menu item.",
                MenuItemCheck = NameCheck(typeof(AxMenuItemDisplay), "A display menu item"),
                PrivilegeCheck = NameCheck(typeof(AxSecurityPrivilege), "A security privilege"),
            };
            _menuItem.Follow(NamePage.TechnicalNameBox);
            Pages.Add(new MenuItemPage(_menuItem));

            AddReviewPage();
        }

        protected override List<Artifact> BuildArtifacts()
        {
            var project = SelectedProject;

            var artifacts = new List<Artifact>
            {
                // Each one knows how to generate itself.
                Label(),
                Label("View", " (read)"),
                Label("Maintain", " (delete)"),
            };

            if (_nameTable.CreateTable == true)
            {
                artifacts.Add(new TableComponent(project, _nameTable.TableName, _nameTable.TableType, LabelReference()));
            }

            artifacts.AddRange(new Artifact[]
            {
                new FormComponent(project, NamePage.TechnicalName, LabelReference(),
                    _nameTable.CreateTable == true ? _nameTable.TableName : null),
                new MenuItemDisplayComponent(project, _menuItem.MenuItemName,
                    MenuItemObjectType.Form, NamePage.TechnicalName, LabelReference()),
                new PrivilegeComponent(project, _menuItem.Privileges[0].Name, _menuItem.MenuItemName,
                    EntryPointType.MenuItemDisplay, AccessGrant.ConstructGrantRead(), LabelReference("View")),
                new PrivilegeComponent(project, _menuItem.Privileges[1].Name, _menuItem.MenuItemName,
                    EntryPointType.MenuItemDisplay, AccessGrant.ConstructGrantDelete(), LabelReference("Maintain")),
            });

            // After the menu item it points to.
            if (_menuItemTarget != null && _menuItemTarget.Add)
            {
                artifacts.Add(_menuItemTarget.Target.CreateComponent(SelectedProject, _menuItem.MenuItemName, MenuItemType.Display));
            }

            return artifacts;
        }
    }
}
