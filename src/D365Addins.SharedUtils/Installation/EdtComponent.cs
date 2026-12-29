using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Creates an extended data type in the project's model and adds it to the project. An existing one can be written
    /// over with one of the same kind only: its kind is its class and cannot change.
    /// </summary>
    public sealed class EdtComponent : ElementComponent
    {
        private readonly EdtKind kind;
        private readonly string label;
        private readonly string extends;
        private readonly int? stringSize;
        private readonly string enumType;

        /// <param name="extends">The EDT it extends, or null/empty for none.</param>
        /// <param name="stringSize">
        /// The size of a String EDT (-1 for Memo), or null for the default. Written only when the EDT extends none:
        /// one that extends another inherits its size.
        /// </param>
        /// <param name="enumType">The base enum, for an Enum EDT; ignored for the other kinds.</param>
        public EdtComponent(D365Project project, string edtName, EdtKind kind, string label,
                            string extends, int? stringSize, string enumType)
            : base(project, ExtendedDataTypes.DisplayText(kind), edtName, typeof(AxEdt))
        {
            this.kind = kind;
            this.label = label;
            this.extends = extends;
            this.stringSize = stringSize;
            this.enumType = enumType;
        }

        protected override void Write(ModelSaveInfo saveInfo)
        {
            CheckSameKind();

            AxEdt edt = ExtendedDataTypes.Create(kind);
            edt.Name = Name;
            edt.Label = label;
            if (!string.IsNullOrWhiteSpace(extends))
            {
                edt.Extends = extends.Trim();
            }

            // An EDT that extends another inherits its size: Visual Studio puts the default back when Extends is
            // set (EdtStringExtendsChangeRule), so that nothing is written. Only a root EDT carries one.
            var stringEdt = edt as AxEdtString;
            if (stringEdt != null && stringSize.HasValue && string.IsNullOrWhiteSpace(extends))
            {
                stringEdt.StringSize = stringSize.Value;
            }

            // Visual Studio writes the base enum even when it comes from the EDT extended: so does this.
            var enumEdt = edt as AxEdtEnum;
            if (enumEdt != null && !string.IsNullOrWhiteSpace(enumType))
            {
                enumEdt.EnumType = enumType.Trim();
            }

            if (Exists) MetaModelUtils.MetaModelService.UpdateExtendedDataType(edt, saveInfo);
            else MetaModelUtils.MetaModelService.CreateExtendedDataType(edt, saveInfo);
        }

        private void CheckSameKind()
        {
            AxEdt existing = Exists ? MetaModelUtils.MetaModelService.GetExtendedDataType(Name) : null;
            EdtKind? existingKind = existing == null ? null : ExtendedDataTypes.KindOf(existing);

            if (existing != null && existingKind != kind)
            {
                throw new InvalidOperationException(Name + " is an " +
                    (existingKind.HasValue ? ExtendedDataTypes.DisplayText(existingKind.Value) : existing.GetType().Name) +
                    ": it cannot be overwritten with an " + ExtendedDataTypes.DisplayText(kind) + ".");
            }
        }
    }
}
