using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using System;
using System.ComponentModel.Composition;

namespace D365Addins.CreateEditEnum
{
    /// <summary>The add-in in Dynamics 365 &gt; Addins, and on Solution Explorer's menu.</summary>
    [Export(typeof(IMainMenu))]
    public class MainMenuAddIn : MainMenuBase
    {
        public override string Caption => AddinResources.CreateEditEnum;

        public override string Name => "CreateEditEnum";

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
