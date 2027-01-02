using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using System;
using System.ComponentModel.Composition;

namespace D365Addins.ExtendMethod
{
    /// <summary>The add-in on the designer's right-click menu of a method, on any element.</summary>
    [Export(typeof(IDesignerMenu))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IMethodBase))]
    public class DesignerContextMenuAddIn : DesignerMenuBase
    {
        public override string Caption => AddinResources.ExtendMethod;

        public override string Name => "ExtendMethod";

        public override void OnClick(AddinDesignerEventArgs e)
        {
            try
            {
                AddinService.ExtendMethod(e);
            }
            catch (Exception ex)
            {
                CoreUtility.HandleExceptionWithErrorMessage(ex);
            }
        }
    }
}
