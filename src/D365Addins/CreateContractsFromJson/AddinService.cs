using D365Addins.SharedUtils;

namespace D365Addins.CreateContractsFromJson
{
    internal static class AddinService
    {
        public static void Launch()
        {
            MetaModelUtils.InitFromDesigner(null);
            new SetupWizard().RunDialog(AddinResources.CreateContractsFromJson);
        }
    }
}
