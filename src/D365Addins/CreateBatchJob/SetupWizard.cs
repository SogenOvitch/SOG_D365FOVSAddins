using D365Addins.SharedUtils;

using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;

using WizardKit.Templates;

namespace D365Addins.CreateBatchJob
{
    internal sealed class SetupWizard : ElementWizard
    {
        private ClassPage _contractPage;
        private ClassPage _servicePage;
        private ClassPage _controllerPage;
        private MenuItemFieldSet _menuItem;
        /// <summary>Refers to the menu item where the wizard was started: a button on a form control, an element in a menu; null elsewhere.</summary>
        private DesignerTargetFieldSet<IMenuItemTarget> _menuItemTarget;

        protected override void BuildPages()
        {
            AddIntroPage("Create batch job",
                "Use this wizard to start a SysOperation process, run from its dialog or in batch.",
                new[]
                {
                    "A project for the batch job, in a model that has a label file",
                },
                new[]
                {
                    "Labels of the batch job and of its privilege",
                    "Data contract, service and controller classes",
                    "Action menu item, and the security privilege to run it",
                },
                new[]
                {
                    "Add the parameters to the data contract class",
                    "Write the process in process(), in the service class",
                });

            AddNamePage("Batch job name",
                "Start it with your own prefix, if you use one. The names of all generated artifacts will start with it.",
                typeof(AxMenuItemAction), "An action menu item");
            if (MetaModelUtils.CurrentMenuItemTarget != null)
            {
                _menuItemTarget = new DesignerTargetFieldSet<IMenuItemTarget>(MetaModelUtils.CurrentMenuItemTarget);
                _menuItemTarget.InsertUnderProject(NamePage);
            }

            _contractPage = AddClassPage("Data contract",
                "Name the data contract class, which holds the parameters of the batch job.", "Contract");
            _servicePage = AddClassPage("Service",
                "Name the service class, which does the work of the batch job.", "Service");
            _controllerPage = AddClassPage("Controller",
                "Name the controller class, and the menu item and security privilege that will be used to run the batch job.",
                "Controller");

            _menuItem = new MenuItemFieldSet(
                Privilege("Maintain", "Users will need this privilege to run the batch job.", " (delete)"))
            {
                MenuItemHint = "Users will run the batch job from this action menu item.",
                MenuItemCheck = NameCheck(typeof(AxMenuItemAction), "An action menu item"),
                PrivilegeCheck = NameCheck(typeof(AxSecurityPrivilege), "A security privilege"),
            };
            _menuItem.InsertInto(_controllerPage, _controllerPage.RowAfter(_controllerPage.TechnicalNameBox));
            _menuItem.Follow(NamePage.TechnicalNameBox);
            _menuItem.AddLabelTexts(NamePage.LabelFields);

            AddReviewPage();
        }

        protected override List<Artifact> BuildArtifacts()
        {
            var project = SelectedProject;

            var artifacts = new List<Artifact>
            {
                // Each one knows how to generate itself.
                Label(),
                Label(_menuItem.Privileges[0]),
                new EmptyDataContractComponent(project,
                    _contractPage.TechnicalName),
                new EmptyServiceComponent(project, _servicePage.TechnicalName,
                    _contractPage.TechnicalName),
                new EmptyControllerComponent(project,
                    _controllerPage.TechnicalName, _contractPage.TechnicalName, _servicePage.TechnicalName, LabelReference()),
                new MenuItemActionComponent(project, _menuItem.MenuItemName,
                    MenuItemObjectType.Class, _controllerPage.TechnicalName, LabelReference()),
                new PrivilegeComponent(project, _menuItem.Privileges[0].Name, _menuItem.MenuItemName,
                    EntryPointType.MenuItemAction, AccessGrant.ConstructGrantDelete(), LabelReference(_menuItem.Privileges[0])),
            };

            // After the menu item it points to.
            if (_menuItemTarget != null && _menuItemTarget.Add)
            {
                artifacts.Add(_menuItemTarget.Target.CreateComponent(SelectedProject, _menuItem.MenuItemName, MenuItemType.Action));
            }

            return artifacts;
        }
    }
}
