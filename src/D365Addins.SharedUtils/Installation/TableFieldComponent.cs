using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Commands;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Adds a field of an extended data type to the table node a designer add-in was started on, then adds the table
    /// or table extension it went into to the project. The field is named after the EDT, typed after its kind, as
    /// Visual Studio does when an EDT is dropped on a table.
    /// <list type="bullet">
    /// <item>Document in the project's model: added in the open designer, by its own New command, then saved.</item>
    /// <item>Otherwise: added to an extension of the table in the project's model, reused or created, written to disk.</item>
    /// </list>
    /// </summary>
    public sealed class TableFieldComponent : Artifact
    {
        private readonly D365Project project;
        private readonly TableDesignerContext target;
        private readonly string edtName;

        public TableFieldComponent(D365Project project, TableDesignerContext target, string edtName)
            : base("Table field", edtName + " in " + target.DisplayText)
        {
            this.project = project;
            this.target = target;
            this.edtName = edtName;
            ExistingRule = ExistingArtifactRule.Keep;
        }

        /// <summary>Whether the designer's fields, or those of the extension the field would go into, have one of the EDT.</summary>
        public override bool CheckExists()
        {
            var model = project.ModelInfo.AxModelInfo;
            if (target.BelongsTo(model))
            {
                return target.Fields.Any(x => IsOurs(x.ExtendedDataType));
            }

            string extensionName = ExtensionUtils.FindInModel(MetaModelUtils.MetadataProvider.TableExtensions, target.BaseName, model);
            return extensionName != null && MetaModelUtils.MetaModelService.GetTableExtension(extensionName).Fields
                .Any(x => IsOurs(x.ExtendedDataType));
        }

        private bool IsOurs(string extendedDataType)
        {
            return string.Equals(extendedDataType, edtName, StringComparison.OrdinalIgnoreCase);
        }

        public override Task GenerateAsync()
        {
            var model = project.ModelInfo.AxModelInfo;

            // Read now: the EDT is the one the previous step created, or one that was there already.
            AxEdt edt = MetaModelUtils.MetaModelService.GetExtendedDataType(edtName)
                ?? throw new InvalidOperationException("Extended data type " + edtName + " was not found: no field added.");
            var fieldType = TableFieldTypes.Of(edt);
            // Read before the designer adds its own, so the generated name of the new one does not count.
            string fieldName = ExtensionUtils.UniqueName(edt.Name, TableFieldNames.Taken(target));

            MetadataReference element;

            if (target.BelongsTo(model))
            {
                AddInDesigner(fieldType, edt, fieldName);
                target.SaveDesigner();
                element = new MetadataReference(target.RootName, target.RootType);
            }
            else
            {
                string extensionName = AddToExtension(model, fieldType, edt, fieldName);
                element = new MetadataReference(extensionName, typeof(AxTableExtension));
            }

            project.AddElement(element.Name, element.MetadataType);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Why no field can go on the target for a project in <paramref name="model"/>, or null: the designer's New on
        /// its Fields node in the designer's model, the table's model and the package reference otherwise. Any field
        /// type: the EDT's is not chosen yet.
        /// </summary>
        public static string CannotAddReason(TableDesignerContext target, ModelInfo model)
        {
            if (target.BelongsTo(model))
            {
                return TableFieldTypes.All.Any(x => DesignerCommands.CanAdd(target.FieldsNode, x.DomainClassId))
                    ? null
                    : "The designer of " + target.RootName + " offers no New field on its Fields.";
            }

            var tableModel = MetaModelUtils.MetaModelService.GetTableModelInfo(target.BaseName).FirstOrDefault();
            return tableModel == null
                ? NoModelMessage(target)
                : ExtensionUtils.MissingReference(model, tableModel, "table " + target.BaseName);
        }

        private static string NoModelMessage(TableDesignerContext target)
        {
            return "Table " + target.BaseName + " is in no model: it cannot be extended.";
        }

        // ================= In the designer =================

        /// <summary>
        /// Runs the designer's New > String, Integer... on its Fields node, so it does what a click there does. The
        /// field goes last, then after the field clicked, if any. Setting the EDT then runs Visual Studio's own rules:
        /// IgnoreEDTRelation, the base enum of an Enum field, the default size of a String field.
        /// </summary>
        private void AddInDesigner(TableFieldTypes fieldType, AxEdt edt, string fieldName)
        {
            var fieldsNode = target.FieldsNode;

            if (DesignerCommands.CanAdd(fieldsNode, fieldType.DomainClassId) == false)
            {
                throw new InvalidOperationException("The designer of " + target.RootName + " offers no New " +
                    fieldType.DisplayText + " on its Fields.");
            }

            // The new field is the one that was not there before.
            var before = new HashSet<string>(target.Fields.Select(x => x.Name), StringComparer.OrdinalIgnoreCase);

            ((ICommandProvider)fieldsNode).ExecuteAdd(fieldType.DomainClassId);

            var added = target.Fields.FirstOrDefault(x => before.Contains(x.Name) == false);
            if (added == null)
            {
                throw new InvalidOperationException("The designer did not add the field to " + target.RootName + ".");
            }

            added.ExtendedDataType = edt.Name;
            // After the EDT, in case setting it renames the field.
            added.Name = fieldName;

            // Started on a field: Move Up takes the new one right after it, one undo step per move. A field of the
            // table in an extension designer is not among the extension's own: the new field then stays last.
            var after = target.Node as IBaseField;
            if (after != null)
            {
                DesignerCommands.MoveAfter(added, added.Name, after.Name,
                    () => target.Fields.Select(x => x.Name).ToList());
            }
        }

        // ================= In a table extension =================

        /// <returns>The name of the extension the field went into.</returns>
        private string AddToExtension(ModelInfo model, TableFieldTypes fieldType, AxEdt edt, string fieldName)
        {
            var tableModel = MetaModelUtils.MetaModelService.GetTableModelInfo(target.BaseName).FirstOrDefault()
                ?? throw new InvalidOperationException(NoModelMessage(target));
            ExtensionUtils.CheckReferences(model, tableModel, "table " + target.BaseName);

            var extensions = MetaModelUtils.MetadataProvider.TableExtensions;
            string existing = ExtensionUtils.FindInModel(extensions, target.BaseName, model);
            bool created = existing == null;
            var extension = created
                ? new AxTableExtension { Name = ExtensionUtils.NewName(extensions, target.BaseName, model.Name) }
                : MetaModelUtils.MetaModelService.GetTableExtension(existing);

            extension = ExtensionUtils.Change(extension, created, model, x => x.Fields.Add(fieldType.Create(edt, fieldName)));
            return extension.Name;
        }
    }
}
