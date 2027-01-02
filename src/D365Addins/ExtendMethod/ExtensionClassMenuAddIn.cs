using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Classes;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.DataEntityViews;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Maps;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Views;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using System;
using System.ComponentModel.Composition;

namespace D365Addins.ExtendMethod
{
    /// <summary>
    /// The add-in on the designer's right-click menu of what an extension class can extend: an element or its extension, a
    /// data source, a field of a data source or a control of a form.
    /// </summary>
    [Export(typeof(IDesignerMenu))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IClassItem))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(ITable))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(ITableExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IView))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IViewExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IMap))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IDataEntityView))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IDataEntityViewExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IForm))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormDataSourceRoot))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormDataSourceField))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormControl))]
    public class ExtensionClassMenuAddIn : DesignerMenuBase
    {
        public override string Caption => AddinResources.CreateExtensionClass;

        public override string Name => "CreateExtensionClass";

        public override void OnClick(AddinDesignerEventArgs e)
        {
            try
            {
                AddinService.CreateClass(e);
            }
            catch (Exception ex)
            {
                CoreUtility.HandleExceptionWithErrorMessage(ex);
            }
        }
    }
}
