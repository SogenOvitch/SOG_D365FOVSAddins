using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using Menus = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus;
using System;
using System.ComponentModel.Composition;

namespace D365Addins.CreateBatchJob
{
    /// <summary>
    /// TODO: Say a few words about what your AddIn is going to do
    /// </summary>
    [Export(typeof(IDesignerMenu))]
    // TODO: This addin will show when user right clicks on a form root node or table root node. 
    // If you need to specify any other element, change this AutomationNodeType value.
    // You can specify multiple DesignerMenuExportMetadata attributes to meet your needs
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IForm))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(ITable))]
    // On a form control: the wizard can also add a button for its menu item there.
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormControl))]
    // On a menu, a menu extension or one of their elements: the wizard can also add an element for its menu item there.
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(Menus.IMenu))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(Menus.IMenuExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(Menus.IMenuElement))]
    public class DesignerContextMenuAddIn : DesignerMenuBase
    {
        #region Member variables
        private const string addinName = "CreateBatchJob";
        #endregion

        #region Properties
        /// <summary>
        /// Caption for the menu item. This is what users would see in the menu.
        /// </summary>
        public override string Caption
        {
            get
            {
                return AddinResources.CreateBatchJob;
            }
        }

        /// <summary>
        /// Unique name of the add-in
        /// </summary>
        public override string Name
        {
            get
            {
                return DesignerContextMenuAddIn.addinName;
            }
        }
        #endregion

        #region Callbacks
        /// <summary>
        /// Called when user clicks on the add-in menu
        /// </summary>
        /// <param name="e">The context of the VS tools and metadata</param>
        public override void OnClick(AddinDesignerEventArgs e)
        {
            try
            {
                AddinService.Launch(e);
            }
            catch (Exception ex)
            {
                CoreUtility.HandleExceptionWithErrorMessage(ex);
            }
        }
        #endregion
    }
}