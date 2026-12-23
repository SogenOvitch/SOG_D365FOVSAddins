using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using D365Addins.SharedUtils;
using System;
using System.ComponentModel.Composition;
using System.Linq;

namespace D365Addins.AutoFillPatternDesign
{
    /// <summary>
    /// Fills the node clicked in a form designer with a pattern the user picks: the Design with a form pattern, a
    /// container control with a subpattern. In a form-extension designer, a container control the extension adds.
    /// What was under the node is replaced, then the subpatterns of the new containers are filled in turn; the
    /// designer is reloaded to show it.
    /// </summary>
    [Export(typeof(IDesignerMenu))]
    // The Design node, and every kind of control: those no pattern applies to are refused on click.
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormDesign))]
    [DesignerMenuExportMetadata(AutomationNodeType = typeof(IFormControl))]
    public class DesignerContextMenuAddIn : DesignerMenuBase
    {
        #region Member variables
        private const string addinName = "AutoFillPatternDesign";
        #endregion

        #region Properties
        /// <summary>
        /// Caption for the menu item. This is what users would see in the menu.
        /// </summary>
        public override string Caption
        {
            get
            {
                return AddinResources.AutoFillPatternDesign;
            }
        }

        /// <summary>
        /// Unique name of the add-in
        /// </summary>
        public override string Name
        {
            get
            {
                return DesignerContextMenuAddIn.addinName;
            }
        }
        #endregion

        #region Callbacks
        /// <summary>
        /// Called when user clicks on the add-in menu
        /// </summary>
        /// <param name="e">The context of the VS tools and metadata</param>
        public override void OnClick(AddinDesignerEventArgs e)
        {
            try
            {
                MetaModelUtils.InitFromDesigner(e);

                // The element the designer edits, as it holds it, unsaved changes included.
                var extension = MetaModelUtils.CurrentFormExtension;
                ISingleKeyedMetadata<string> element;
                string formName;

                if (extension != null)
                {
                    CheckThrowAllowedExtension();
                    element = extension;
                    formName = MetaModelUtils.FormNameOf(extension);
                }
                else
                {
                    MetaModelUtils.CheckThrowAllowedForm();
                    element = MetaModelUtils.CurrentForm;
                    formName = MetaModelUtils.CurrentForm.Name;
                }

                // Null: the Design node.
                string controlName = e.SelectedElement is IFormDesign ? null : ((IFormControl)e.SelectedElement).Name;

                var target = FormService.FindTarget(element, controlName)
                    ?? throw new InvalidOperationException(NotFoundMessage(element, formName, controlName));

                // A part of a container's pattern takes only the subpatterns that part lists, as in Visual Studio.
                var part = FormService.PartOf(FormService.DesignOf(element, formName), target);

                var patterns = FormService.PatternsFor(target, part);
                if (patterns.Count == 0)
                {
                    throw new InvalidOperationException(NoPatternMessage(target, part));
                }

                var dialog = new PatternPickerDialog(patterns.Select(x => x.FriendlyName),
                    patterns.FirstOrDefault(x => x.Name == target.Pattern)?.FriendlyName,
                    forTarget: target is AxFormDesign ? "form design" : $"form control (name: {target.Name})",
                    // New controls in an extension get a prefix, which the user can change.
                    namePrefix: extension != null ? AddinResources.ExtensionNamePrefix : null);

                if (dialog.ShowDialog() != true) return;

                var pattern = patterns.First(x => x.FriendlyName == dialog.SelectedPattern);

                var file = DesignerFile.Of(element.Name, extension != null ? typeof(AxFormExtension) : typeof(AxForm));
                FormService.ApplyPattern(file, formName, controlName, pattern, dialog.AddOptional, dialog.NamePrefix);
            }
            catch (Exception ex)
            {
                CoreUtility.HandleExceptionWithErrorMessage(ex);
            }
        }
        #endregion

        /// <summary>The extension's own model, which must not be read-only: the extension is rewritten.</summary>
        private static void CheckThrowAllowedExtension()
        {
            var model = MetaModelUtils.CurrentFormExtensionModelInfo;
            if (model == null || model.Readonly)
            {
                throw new InvalidOperationException("Form extension " + MetaModelUtils.CurrentFormExtension.Name +
                    " was not found, or its model is read-only.");
            }
        }

        private static string NoPatternMessage(IPatternable target, PatternPart part)
        {
            if (part == null)
            {
                return "No pattern applies to " + target.Name + " (" + ((AxFormControl)target).Type +
                    "): start from the Design node, a group or a tab page.";
            }

            string owner = part.Owner is AxFormDesign ? "the Design" : part.Owner.Name;
            return target.Name + " is the part \"" + part.DisplayName + "\" of pattern \"" + part.Pattern.FriendlyName +
                "\" on " + owner + ", and that part takes no subpattern.";
        }

        private static string NotFoundMessage(ISingleKeyedMetadata<string> element, string formName, string controlName)
        {
            if (!(element is AxFormExtension))
            {
                return "Control " + controlName + " was not found in form " + formName + ".";
            }

            // A base control, or one another extension adds: the designer shows them merged.
            string what = controlName == null
                ? "The Design is form " + formName + "'s own"
                : controlName + " is not added by extension " + element.Name;
            return what + ": in the designer of a form extension, patterns fill only the containers it adds.";
        }
    }
}