using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;

namespace D365Addins.SharedUtils
{
    /// <summary>The control names a form already uses, which a new control's name must not repeat.</summary>
    public static class FormControlNames
    {
        /// <summary>
        /// Those of the form, of every extension of it, and of the open designer, unsaved ones included. Names are
        /// unique across a form and all its extensions.
        /// </summary>
        public static ISet<string> Taken(FormDesignerContext target)
        {
            var names = Taken(target.BaseName, edited: null);

            foreach (var control in FormDesignerTree.AllControls(target.Design))
            {
                names.Add(control.Name);
            }
            return names;
        }

        /// <summary>
        /// Those of the form and of every extension of it, as on disk, except <paramref name="edited"/>: the form or one
        /// of its extensions, being changed in memory, whose names count instead of those of its file.
        /// </summary>
        public static ISet<string> Taken(string formName, ISingleKeyedMetadata<string> edited)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var form = edited as AxForm ?? MetaModelUtils.MetaModelService.GetForm(formName);
            if (form?.Design != null)
            {
                AddAll(names, form.Design);
            }

            var editedExtension = edited as AxFormExtension;
            AddAll(names, editedExtension);

            foreach (string extensionName in ExtensionUtils.NamesOf(MetaModelUtils.MetadataProvider.FormExtensions, formName))
            {
                if (editedExtension != null && string.Equals(extensionName, editedExtension.Name, StringComparison.OrdinalIgnoreCase)) continue;

                AddAll(names, MetaModelUtils.MetaModelService.GetFormExtension(extensionName));
            }
            return names;
        }

        /// <summary>The controls an extension adds, at any depth.</summary>
        private static void AddAll(ISet<string> names, AxFormExtension extension)
        {
            if (extension?.Controls == null) return;

            foreach (var extensionControl in extension.Controls)
            {
                var control = extensionControl.FormControl;
                if (control == null) continue;

                names.Add(control.Name);
                if (control is IFormControlCollection children)
                {
                    AddAll(names, children);
                }
            }
        }

        private static void AddAll(ISet<string> names, IFormControlCollection collection)
        {
            for (int i = 0; i < collection.ControlCount(); i++)
            {
                var control = collection.GetControl(i);
                names.Add(control.Name);

                if (control is IFormControlCollection children)
                {
                    AddAll(names, children);
                }
            }
        }
    }
}
