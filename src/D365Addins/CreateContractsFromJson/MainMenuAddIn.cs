using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using System;
using System.ComponentModel.Composition;

namespace D365Addins.CreateContractsFromJson
{
    /// <summary>The add-in in Dynamics 365 &gt; Addins, and on Solution Explorer's menu.</summary>
    [Export(typeof(IMainMenu))]
    public class MainMenuAddIn : MainMenuBase
    {
        public override string Caption => AddinResources.CreateContractsFromJson;

        public override string Name => "CreateContractsFromJson";

        public override void OnClick(AddinEventArgs e)
        {
            try
            {
                AddinService.Launch();
            }
            catch (Exception ex)
            {
                CoreUtility.HandleExceptionWithErrorMessage(ex);
            }
        }
    }
}
