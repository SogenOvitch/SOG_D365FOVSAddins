using D365Addins.SharedUtils;

using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateSSRS
{
    internal sealed class SetupWizard : ElementWizard
    {
        private DataContractPage _contractPage;
        private DataProviderPage _providerPage;
        private ClassPage _controllerPage;
        private MenuItemFieldSet _menuItem;
        /// <summary>Refers to the menu item where the wizard was started: a button on a form control, an element in a menu; null elsewhere.</summary>
        private DesignerTargetFieldSet<IMenuItemTarget> _menuItemTarget;

        protected override void BuildPages()
        {
            AddIntroPage("Create SSRS report",
                "Use this wizard to start a report on a data provider (RDP) class from scratch.",
                new[]
                {
                    "A project for the report, in a model that has a label file",
                    "The tables of the report datasets, unless the wizard creates the first one",
                    "A query to filter the report data with (optional)",
                },
                new[]
                {
                    "Labels of the report and of its privilege",
                    "Data contract, data provider and controller classes",
                    "Temporary table for the report data (optional)",
                    "SSRS report, with a dataset for each table",
                    "Output menu item, and the security privilege to run it",
                },
                new[]
                {
                    "Fill the tables in processReport(), in the data provider class",
                    "Design the report, and deploy it",
                });

            AddNamePage("Report name",
                "Start it with your own prefix, if you use one. The names of all generated artifacts will start with it.",
                typeof(AxReport), "An SSRS report");
            if (MetaModelUtils.CurrentMenuItemTarget != null)
            {
                _menuItemTarget = new DesignerTargetFieldSet<IMenuItemTarget>(MetaModelUtils.CurrentMenuItemTarget);
                _menuItemTarget.InsertUnderProject(NamePage);
            }

            _contractPage = AddClassPage(new DataContractPage(), "Contract");

            _providerPage = AddClassPage(new DataProviderPage { ShowQuery = true, QueryCheck = QuerySearchEngine.Check }, "DP");
            _providerPage.TableFields.TableNameCheck = NameCheck(typeof(AxTable), "A table");
            _providerPage.Entered += (s, e) => _providerPage.SuggestTableName(NamePage.TechnicalName, "Tmp");

            _controllerPage = AddClassPage("Controller",
                "Name the controller class, and the menu item and security privilege that will be used to run the report.",
                "Controller");
            _menuItem = new MenuItemFieldSet(
                new PrivilegeField("View", hint: "Users will need this privilege to run the report."))
            {
                MenuItemHint = "Users will run the report from this output menu item.",
                MenuItemCheck = NameCheck(typeof(AxMenuItemOutput), "An output menu item"),
                PrivilegeCheck = NameCheck(typeof(AxSecurityPrivilege), "A security privilege"),
            };
            _menuItem.InsertInto(_controllerPage, _controllerPage.RowAfter(_controllerPage.TechnicalNameBox));
            _menuItem.Follow(NamePage.TechnicalNameBox);

            // ---- Lookups --------------------------------------------------------
            // Type columns: data types on the contract, tables on the provider.
            Lookups.Attach(_contractPage.Grid, _contractPage.TypeColumn,
                           new DataTypeLookupProvider(new DataTypeSearchEngine()));
            Lookups.Attach(_providerPage.Grid, _providerPage.TypeColumn,
                           new TableLookupProvider(new TableSearchEngine()));
            Lookups.Attach(_providerPage.QueryBox, new QueryLookupProvider(new QuerySearchEngine()));

            // ---- Validation -----------------------------------------------------
            // Type columns: what was typed has to exist, within what the lookup of the column offers.
            _contractPage.Leaving += (s, e) => MetaModelUtils.CheckTypes(e, _contractPage, MetaModelUtils.IsDataType,
                                                          "a base type, an extended data type or a base enum");
            _providerPage.Leaving += (s, e) => MetaModelUtils.CheckTypes(e, _providerPage, MetaModelUtils.IsTable, "a table");

            AddReviewPage();
        }

        protected override List<Artifact> BuildArtifacts()
        {
            var project = SelectedProject;
            bool hasQuery = !string.IsNullOrWhiteSpace(_providerPage.QueryName);

            var artifacts = new List<Artifact>
            {
                // Each one knows how to generate itself.
                Label(),
                Label("View", " (read)"),
                new DataContractComponent(project,
                    _contractPage.TechnicalName, _contractPage.Properties),
                new DataProviderComponent(project, _providerPage.TechnicalName,
                    _contractPage.TechnicalName, _providerPage.Properties, _providerPage.QueryName),
                new SSRSReportComponent(project, NamePage.TechnicalName,
                    _providerPage.TechnicalName, _providerPage.Properties, _contractPage.Properties, hasQuery),
                new SSRSControllerComponent(project,
                    _controllerPage.TechnicalName, NamePage.TechnicalName, LabelReference()),
                new MenuItemOutputComponent(project, _menuItem.MenuItemName,
                    MenuItemObjectType.Class, _controllerPage.TechnicalName, LabelReference()),
                new PrivilegeComponent(project, _menuItem.Privileges[0].Name, _menuItem.MenuItemName,
                    EntryPointType.MenuItemOutput, AccessGrant.ConstructGrantRead(), LabelReference("View")),
            };

            if (_providerPage.CreateTable == true)
            {
                // Before the data provider that uses it.
                artifacts.Insert(3, new TableComponent(project, _providerPage.TableName,
                    _providerPage.TableType, LabelReference()));
            }

            // After the menu item it points to.
            if (_menuItemTarget != null && _menuItemTarget.Add)
            {
                artifacts.Add(_menuItemTarget.Target.CreateComponent(SelectedProject, _menuItem.MenuItemName, MenuItemType.Output));
            }

            return artifacts;
        }
    }
}
