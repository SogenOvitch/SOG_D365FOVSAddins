using D365Addins.SharedUtils;

using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;

using System;

namespace D365Addins.ExtendMethod
{
    internal static class AddinService
    {
        /// <summary>From a method: writes the one that wraps it.</summary>
        public static void ExtendMethod(AddinDesignerEventArgs designerEventArgs)
        {
            Run(designerEventArgs, AddinResources.ExtendMethod, () =>
            {
                var method = DesignerMethod.Of((IMethodBase)designerEventArgs.SelectedElement);
                string problem = method.Problem();
                if (problem != null) throw new InvalidOperationException(problem);

                return new SetupWizard(method);
            });
        }

        /// <summary>From an element, or a part of a form: creates the extension class alone.</summary>
        public static void CreateClass(AddinDesignerEventArgs designerEventArgs)
        {
            Run(designerEventArgs, AddinResources.CreateExtensionClass,
                () => new SetupWizard(DesignerTarget.Of((IElementDefinition)designerEventArgs.SelectedElement)));
        }

        private static void Run(AddinDesignerEventArgs designerEventArgs, string title, Func<SetupWizard> createWizard)
        {
            MetaModelUtils.InitFromDesigner(designerEventArgs);

            SetupWizard wizard;
            try
            {
                wizard = createWizard();
            }
            catch (InvalidOperationException ex)
            {
                // Said at once: there is nothing to fill in for what cannot be extended.
                CoreUtility.DisplayError(ex.Message);
                return;
            }
            wizard.RunDialog(title);
        }
    }
}
