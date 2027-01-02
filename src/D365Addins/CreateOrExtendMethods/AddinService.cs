using D365Addins.SharedUtils;

using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;

using System;

namespace D365Addins.CreateOrExtendMethods
{
    internal static class AddinService
    {
        /// <summary>From a menu that knows no element, or the X++ editor: starts on what the user is on.</summary>
        public static void Launch()
        {
            MetaModelUtils.Init();
            Run(MethodSelection.OfWindow());
        }

        public static void Launch(AddinDesignerEventArgs designerEventArgs)
        {
            MetaModelUtils.InitFromDesigner(designerEventArgs);

            MethodSelection selection;
            try
            {
                selection = MethodSelection.OfNode((IElementDefinition)designerEventArgs.SelectedElement);
            }
            catch (InvalidOperationException ex)
            {
                CoreUtility.DisplayError(ex.Message);
                return;
            }
            Run(selection);
        }

        private static void Run(MethodSelection selection)
        {
            new SetupWizard(selection).RunDialog(AddinResources.CreateOrExtendMethods);
        }
    }
}
