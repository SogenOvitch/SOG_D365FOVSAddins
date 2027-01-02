using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Classes;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.DataEntityViews;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Maps;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Views;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using System;
using System.ComponentModel.Composition;

namespace D365Addins.CreateOrExtendMethods
{
    /// <summary>The add-in on the designer's right-click menu of what has methods, of its methods and of each of them.</summary>
    [Export(typeof(IDesignerMenu))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IMethodBase))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IClassItem))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IClassItemHasMethods))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(ITable))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(ITableExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(ITableHasMethods))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IView))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IViewExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IViewHasMethods))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IMap))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IMapHasMethods))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IDataEntityView))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IDataEntityViewExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IDataEntityViewHasMethods))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IForm))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormHasMethods))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormDataSourceRoot))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormDataSourceField))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormControl))]
    public class DesignerContextMenuAddIn : DesignerMenuBase
    {
        public override string Caption => AddinResources.CreateOrExtendMethods;

        public override string Name => "CreateOrExtendMethods";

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
    }
}
