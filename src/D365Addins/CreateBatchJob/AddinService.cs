using D365Addins.SharedUtils;

namespace D365Addins.CreateBatchJob
{
    public class AddinService
    {
        public static void Launch(Microsoft.Dynamics.Framework.Tools.Extensibility.AddinDesignerEventArgs designerEventArgs = null)
        {
            MetaModelUtils.InitFromDesigner(designerEventArgs);
            new SetupWizard().RunDialog(AddinResources.CreateBatchJob);
        }
    }
}
