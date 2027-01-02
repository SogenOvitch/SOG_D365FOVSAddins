using D365Addins.SharedUtils;

using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using System;

namespace D365Addins.CreateOrExtendMethods
{
    /// <summary>The add-in on the right-click menu of the X++ editor.</summary>
    public class CodeEditorAddIn : ICodeEditorAddin
    {
        public string Caption => AddinResources.CreateOrExtendMethods;

        public bool CanStartOn(string path)
        {
            return MethodSelection.IsCodeOfElement(path);
        }

        public void Start()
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
