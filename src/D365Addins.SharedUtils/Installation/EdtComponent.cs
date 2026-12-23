using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Creates an extended data type in the project's model, unless one of that name exists, and adds it to the
    /// project. An existing EDT is left as it is: its kind is its class and cannot change.
    /// </summary>
    public sealed class EdtComponent : InstallationComponent
    {
        private readonly D365Project project;
        private readonly string edtName;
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
            : base(ExtendedDataTypes.DisplayText(kind) + " " + edtName)
        {
            this.project = project;
            this.edtName = edtName;
            this.kind = kind;
            this.label = label;
            this.extends = extends;
            this.stringSize = stringSize;
            this.enumType = enumType;
        }

        public override async Task InstallAsync()
        {
            AxEdt edt = MetaModelUtils.MetaModelService.GetExtendedDataType(edtName);

            if (edt != null)
            {
                MarkSuccess("Extended data type " + edtName + " already exists: left as it is.");
            }
            else
            {
                edt = ExtendedDataTypes.Create(kind);
                edt.Name = edtName;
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

                var modelSaveInfo = new ModelSaveInfo(project.ModelInfo.AxModelInfo);
                MetaModelUtils.MetaModelService.CreateExtendedDataType(edt, modelSaveInfo);

                MarkSuccess("Generated " + ExtendedDataTypes.DisplayText(kind) + " " + edtName + ".");
            }

            // typeof(AxEdt), not the EDT's own class: the project looks the element up by that type, and only knows
            // the root one (an AxEdtString reference would fail).
            project.VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
            {
                new MetadataReference(edt.Name, typeof(AxEdt))
            });
        }
    }
}
