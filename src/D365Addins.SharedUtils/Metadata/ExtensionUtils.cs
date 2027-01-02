using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Providers;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// What extensions of any kind share: their naming, finding one in a model, the package reference they need,
    /// saving one, and unique element names.
    /// </summary>
    public static class ExtensionUtils
    {
        /// <summary>The element an extension extends: an extension is named after it, &lt;Base&gt;.&lt;suffix&gt;.</summary>
        public static string BaseNameOf(string extensionName)
        {
            return extensionName.Split('.')[0];
        }

        /// <summary>The extensions of an element, in every model.</summary>
        /// <param name="extensions">The provider of that kind of extension, such as <c>MetadataProvider.FormExtensions</c>.</param>
        public static IEnumerable<string> NamesOf<T>(IReadOnlySingleKeyedMetadataProvider<T> extensions, string baseName)
        {
            string prefix = baseName + ".";
            return extensions.GetPrimaryKeys().Where(x => x.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// An extension of the element in the model: the one named as Visual Studio would name it, else the first by
        /// name. Null when there is none.
        /// </summary>
        public static string FindInModel<T>(IReadOnlySingleKeyedMetadataProvider<T> extensions, string baseName,
                                            ModelInfo model)
        {
            var inModel = new HashSet<string>(extensions.ListObjectsForModel(model.Name), StringComparer.OrdinalIgnoreCase);
            var existing = NamesOf(extensions, baseName).Where(inModel.Contains)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();

            string conventional = ConventionalName(baseName, model.Name);
            return existing.FirstOrDefault(x => string.Equals(x, conventional, StringComparison.OrdinalIgnoreCase))
                ?? existing.FirstOrDefault();
        }

        /// <summary>
        /// &lt;Base&gt;.&lt;Model&gt;, the model name kept to letters, digits and underscores, cut to 79 characters past
        /// 80, numbered from 1 while taken: <c>ExtensionElementProvider.GenerateExtensionName</c> of Visual Studio.
        /// </summary>
        public static string NewName<T>(IReadOnlySingleKeyedMetadataProvider<T> extensions, string baseName, string modelName)
        {
            string name = ConventionalName(baseName, modelName);
            if (name.Length > 80)
            {
                name = name.Substring(0, 79);
            }

            var taken = new HashSet<string>(extensions.GetPrimaryKeys(), StringComparer.OrdinalIgnoreCase);
            string candidate = name;
            for (int i = 1; taken.Contains(candidate); i++)
            {
                candidate = name + i;
            }
            return candidate;
        }

        /// <summary>
        /// An extension compiles in the package of its model, which has to reference the package of what it extends.
        /// Why it does not, or null when it does. Not checked when either model cannot be read.
        /// </summary>
        /// <param name="baseModel">The model of the element extended.</param>
        /// <param name="baseDescription">The element extended, for the message, such as "form CustTable".</param>
        public static string MissingReference(ModelInfo model, ModelInfo baseModel, string baseDescription)
        {
            var descriptor = MetaModelUtils.MetadataProvider.ModelManifest.Read(model.Name) ?? model;

            if (baseModel == null || descriptor.ModuleReferences == null ||
                string.Equals(baseModel.Module, descriptor.Module, StringComparison.OrdinalIgnoreCase) ||
                descriptor.ModuleReferences.Contains(baseModel.Module, StringComparer.OrdinalIgnoreCase))
            {
                return null;
            }

            return "Model " + model.Name + " does not reference package " + baseModel.Module + ", where " +
                baseDescription + " is: add the reference to the model first.";
        }

        /// <summary>The same for an element known by its name: one that does not exist is not checked.</summary>
        /// <param name="description">The kind of element, for the message, such as "table".</param>
        public static string MissingReference(ModelInfo model, Type elementType, string elementName, string description)
        {
            return MissingReference(model, MetadataSearch.ModelsOf(elementName, elementType).FirstOrDefault(), description + " " + elementName);
        }

        /// <summary><see cref="MissingReference(ModelInfo, ModelInfo, string)"/>, thrown.</summary>
        public static void CheckReferences(ModelInfo model, ModelInfo baseModel, string baseDescription)
        {
            string reason = MissingReference(model, baseModel, baseDescription);
            if (reason != null) throw new InvalidOperationException(reason);
        }

        /// <summary>
        /// Changes an extension and saves it: a new one is created, an existing one updated, with what Visual Studio's
        /// own Create extension uses so that its element store knows the element. An existing one open in a designer
        /// is changed through its file instead (<see cref="DesignerFile"/>): the designer is saved first and reloaded
        /// after, so that neither what it had unsaved nor this change is lost.
        /// </summary>
        /// <returns>The extension changed: for one open in a designer, the copy read from its file.</returns>
        public static T Change<T>(T extension, bool created, ModelInfo model, Action<T> change)
            where T : class, ISingleKeyedMetadata<string>
        {
            var file = created ? null : DesignerFile.Find(extension.Name, typeof(T));
            if (file != null)
            {
                file.SaveUnsaved();
                extension = (T)file.Read();
            }

            change(extension);

            if (file != null)
            {
                file.WriteAndReload(extension);
            }
            else if (created)
            {
                DesignMetaModelService.Instance.Create(extension, new ModelSaveInfo(model));
            }
            else
            {
                DesignMetaModelService.Instance.Update(extension, new ModelSaveInfo(model));
            }
            return extension;
        }

        /// <summary><paramref name="wanted"/>, or the first of wanted1, wanted2... that is free.</summary>
        public static string UniqueName(string wanted, ISet<string> taken)
        {
            if (taken.Contains(wanted) == false) return wanted;

            for (int i = 1; ; i++)
            {
                string name = wanted + i;
                if (taken.Contains(name) == false) return name;
            }
        }

        private static string ConventionalName(string baseName, string modelName)
        {
            return baseName + "." + Regex.Replace(modelName, "[^a-zA-Z0-9_]+", string.Empty);
        }
    }
}
