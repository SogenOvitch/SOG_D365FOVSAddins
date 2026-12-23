using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>Form extensions: the one to write into, and the names of their control wrappers.</summary>
    public static class FormExtensionUtils
    {
        private static readonly Random random = new Random();

        /// <summary>
        /// An extension of the form in the model (<see cref="ExtensionUtils.FindInModel{T}"/>), or a new, unsaved one
        /// named as Visual Studio would name it.
        /// </summary>
        public static AxFormExtension FindOrNew(string formName, ModelInfo model, out bool created)
        {
            var extensions = MetaModelUtils.MetadataProvider.FormExtensions;
            string name = ExtensionUtils.FindInModel(extensions, formName, model);

            created = name == null;
            return created
                ? new AxFormExtension { Name = ExtensionUtils.NewName(extensions, formName, model.Name) }
                : MetaModelUtils.MetaModelService.GetFormExtension(name);
        }

        /// <summary>
        /// A name for an extension's wrapper of a control. Visual Studio's look random
        /// (<c>FormExtensionControl5mrj3qx21</c>); only being unique in the extension matters.
        /// </summary>
        public static string NewControlName(AxFormExtension extension)
        {
            const string chars = "abcdefghijklmnopqrstuvwxyz0123456789";
            string name;
            do
            {
                var suffix = new char[8];
                for (int i = 0; i < suffix.Length; i++)
                {
                    suffix[i] = chars[random.Next(chars.Length)];
                }
                name = "FormExtensionControl" + new string(suffix) + "1";
            }
            while (extension.Controls.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)));

            return name;
        }
    }
}
