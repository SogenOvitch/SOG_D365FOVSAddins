using D365Addins.SharedUtils;

using Microsoft.Dynamics.Framework.Tools.Extensibility;

namespace D365Addins.CreateEditEnum
{
    internal static class AddinService
    {
        public static void Launch(AddinDesignerEventArgs designerEventArgs = null)
        {
            MetaModelUtils.InitFromDesigner(designerEventArgs);
            new SetupWizard().RunDialog(AddinResources.CreateEditEnum);
        }
    }
}
