using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>What a project can do with the base enum of a name.</summary>
    public enum EnumAction
    {
        /// <summary>There is none: it can be created.</summary>
        Create,

        /// <summary>It is in the project's model: it can be changed.</summary>
        Change,

        /// <summary>It is in another model and is extensible: an extension in the project's model can add values.</summary>
        Extend,

        /// <summary>Nothing: see <see cref="EnumTarget.Problem"/>.</summary>
        None,
    }

    /// <summary>A value an enum has already, and where it comes from.</summary>
    public sealed class EnumValueOrigin
    {
        internal EnumValueOrigin(AxEnumValue value, string definedIn, bool isOwn)
        {
            Value = value;
            DefinedIn = definedIn;
            IsOwn = isOwn;
        }

        public AxEnumValue Value { get; }

        /// <summary>The enum, or the enum extension that adds the value.</summary>
        public string DefinedIn { get; }

        /// <summary>Whether it is in the element the project can change.</summary>
        public bool IsOwn { get; }
    }

    /// <summary>
    /// The base enum of a name, seen from a project: created when there is none, changed when it is in the project's
    /// model, extended when it is in another one and is extensible.
    /// </summary>
    public sealed class EnumTarget
    {
        private EnumTarget(string name)
        {
            Name = name;
            Values = new EnumValueOrigin[0];
        }

        /// <summary>The name of the enum, written as the enum itself does when it exists.</summary>
        public string Name { get; private set; }

        public EnumAction Action { get; private set; }

        /// <summary>Why nothing can be done, or null.</summary>
        public string Problem { get; private set; }

        /// <summary>The enum, with what its designer has unsaved; null when there is none.</summary>
        public AxEnum Enum { get; private set; }

        /// <summary>The models the enum is in; empty when there is none.</summary>
        public string ModelName { get; private set; } = string.Empty;

        /// <summary>To extend: the extension of the project's model, or the one to create.</summary>
        public string ExtensionName { get; private set; }

        /// <summary>To extend: whether the project's model has an extension of the enum already.</summary>
        public bool ExtensionExists { get; private set; }

        /// <summary>The values it has, those of its extensions of every model after its own.</summary>
        public IReadOnlyList<EnumValueOrigin> Values { get; private set; }

        /// <summary>A name that cannot be one, or is empty, counts as that of an enum to create.</summary>
        public static EnumTarget Of(string name, D365Project project)
        {
            var target = new EnumTarget((name ?? string.Empty).Trim());
            var axEnum = DesignerFile.ReadAsOpen<AxEnum>(target.Name);
            if (axEnum == null || project == null) return target;

            target.Enum = axEnum;
            target.Name = axEnum.Name;

            var model = project.ModelInfo.AxModelInfo;
            var models = MetadataSearch.ModelsOf(axEnum.Name, typeof(AxEnum));
            target.ModelName = string.Join(", ", models.Select(x => x.DisplayName));

            if (models.Any(x => string.Equals(x.Name, model.Name, StringComparison.OrdinalIgnoreCase)))
            {
                target.Action = EnumAction.Change;
            }
            else
            {
                target.Problem =
                    models.Count == 0
                        ? axEnum.Name + " is an enum of the system: it cannot be extended."
                    : !axEnum.IsExtensible
                        ? axEnum.Name + " of model " + target.ModelName + " is not extensible (its Is Extensible property is No): " +
                          "another model cannot add values to it."
                    : ExtensionUtils.MissingReference(model, models[0], "enum " + axEnum.Name);
                target.Action = target.Problem == null ? EnumAction.Extend : EnumAction.None;
            }

            if (target.Action == EnumAction.Extend)
            {
                var extensions = MetaModelUtils.MetadataProvider.EnumExtensions;
                string existing = ExtensionUtils.FindInModel(extensions, axEnum.Name, model);
                target.ExtensionExists = existing != null;
                target.ExtensionName = existing ?? ExtensionUtils.NewName(extensions, axEnum.Name, model.Name);
            }

            target.Values = target.ReadValues().ToList();
            return target;
        }

        private IEnumerable<EnumValueOrigin> ReadValues()
        {
            foreach (AxEnumValue value in Enum.EnumValues)
            {
                yield return new EnumValueOrigin(value, Enum.Name, Action == EnumAction.Change);
            }

            foreach (string name in ExtensionUtils.NamesOf(MetaModelUtils.MetadataProvider.EnumExtensions, Enum.Name)
                                                  .OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                var extension = DesignerFile.ReadAsOpen<AxEnumExtension>(name);
                if (extension == null) continue;

                bool isOwn = ExtensionExists && string.Equals(name, ExtensionName, StringComparison.OrdinalIgnoreCase);
                foreach (AxEnumValue value in extension.EnumValues)
                {
                    yield return new EnumValueOrigin(value, extension.Name, isOwn);
                }
            }
        }
    }
}
