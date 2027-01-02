using D365Addins.SharedUtils;

using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;
using System.Windows.Forms;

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
        /// <summary>Makes it a form for the parameters of a module, with their table.</summary>
        private CheckBox _parametersBox;
        private ParametersPage _parametersPage;
        private bool _createTableBefore;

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
                    "Instead of these, a parameters table and its form, such as CustParameters (optional)",
                    "Display menu item, and the security privileges to view and to maintain",
                },
                new[]
                {
                    "Add the fields of the table, if you created one",
                    "Choose a pattern for the form, unless it has one, and design it",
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

            _parametersBox = new CheckBox { Text = string.Empty, AutoSize = true, UseVisualStyleBackColor = true };
            NamePage.InsertFieldRow(NamePage.RowAfter(NamePage.TechnicalNameBox), "Parameters form", false, _parametersBox);
            NamePage.NudgeFieldTop(_parametersBox, 3);
            NamePage.SetFieldHint(_parametersBox, "For the settings of a module: a table with one record per company, and its form.");
            _parametersBox.CheckedChanged += (s, e) => ShowParameters();
            NamePage.ValidatingFields += (s, e) =>
            {
                string problem = _parametersBox.Checked && SelectedProject != null
                    ? ParametersTableComponent.ProblemIn(SelectedProject.ModelInfo.AxModelInfo) : null;
                if (problem != null) e.Invalid(_parametersBox, problem);
            };
            _parametersPage = new ParametersPage { Project = () => SelectedProject };

            if (MetaModelUtils.CurrentMenuItemTarget != null)
            {
                _menuItemTarget = new DesignerTargetFieldSet<IMenuItemTarget>(MetaModelUtils.CurrentMenuItemTarget);
                _menuItemTarget.InsertUnderProject(NamePage);
            }

            _menuItem = new MenuItemFieldSet(
                Privilege("View", "Users will need this privilege to open the form and read its data.", " (read)",
                    "View privilege name", "View label"),
                Privilege("Maintain", "Users will need this privilege to create, change and delete its data.", " (delete)",
                    "Maintain privilege name", "Maintain label"))
            {
                MenuItemHint = "Users will open the form from this display menu item.",
                MenuItemCheck = NameCheck(typeof(AxMenuItemDisplay), "A display menu item"),
                PrivilegeCheck = NameCheck(typeof(AxSecurityPrivilege), "A security privilege"),
            };
            _menuItem.Follow(NamePage.TechnicalNameBox);
            Pages.Add(new MenuItemPage(_menuItem));
            _menuItem.AddLabelTexts(NamePage.LabelFields);

            AddReviewPage();
        }

        /// <summary>A parameters form cannot do without its table, which is a regular one.</summary>
        private void ShowParameters()
        {
            bool isParameters = _parametersBox.Checked;

            if (isParameters)
            {
                _createTableBefore = _nameTable.CreateTable;
                InsertPageAfter(NamePage, _parametersPage);
            }
            else
            {
                RemovePage(_parametersPage);
            }

            _nameTable.CreateTable = isParameters || _createTableBefore;
            _nameTable.CreateTableBox.Enabled = !isParameters;
            _nameTable.AllowTableType = !isParameters;
        }

        protected override List<Artifact> BuildArtifacts()
        {
            var project = SelectedProject;

            var artifacts = new List<Artifact>
            {
                // Each one knows how to generate itself.
                Label(),
                Label(_menuItem.Privileges[0]),
                Label(_menuItem.Privileges[1]),
            };

            if (_parametersBox.Checked)
            {
                artifacts.Add(new ParametersTableComponent(project, _nameTable.TableName, LabelReference()));
                artifacts.Add(new ParametersFormComponent(project, NamePage.TechnicalName, LabelReference(), _nameTable.TableName)
                {
                    GeneralTab = _parametersPage.GeneralTab,
                    NumberSequenceModule = _parametersPage.NumberSequenceModule,
                });
            }
            else
            {
                if (_nameTable.CreateTable)
                {
                    artifacts.Add(new TableComponent(project, _nameTable.TableName, _nameTable.TableType, LabelReference()));
                }
                artifacts.Add(new FormComponent(project, NamePage.TechnicalName, LabelReference(),
                    _nameTable.CreateTable ? _nameTable.TableName : null));
            }

            artifacts.AddRange(new Artifact[]
            {
                new MenuItemDisplayComponent(project, _menuItem.MenuItemName,
                    MenuItemObjectType.Form, NamePage.TechnicalName, LabelReference()),
                new PrivilegeComponent(project, _menuItem.Privileges[0].Name, _menuItem.MenuItemName,
                    EntryPointType.MenuItemDisplay, AccessGrant.ConstructGrantRead(), LabelReference(_menuItem.Privileges[0])),
                new PrivilegeComponent(project, _menuItem.Privileges[1].Name, _menuItem.MenuItemName,
                    EntryPointType.MenuItemDisplay, AccessGrant.ConstructGrantDelete(), LabelReference(_menuItem.Privileges[1])),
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
