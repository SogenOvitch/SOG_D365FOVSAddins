using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.BaseTypes;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using System;
using System.ComponentModel.Composition;

namespace D365Addins.CreateEditEnum
{
    /// <summary>The add-in on the designer's right-click menu of an enum, an enum extension, or one of their values.</summary>
    [Export(typeof(IDesignerMenu))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IBaseEnum))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IBaseEnumHasBaseEnumValues))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IBaseEnumValue))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IBaseEnumExtension))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IBaseEnumExtensionHasBaseEnumValues))]
    public class DesignerContextMenuAddIn : DesignerMenuBase
    {
        public override string Caption => AddinResources.CreateEditEnum;

        public override string Name => "CreateEditEnum";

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
