using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// A parameters table, such as <c>CustParameters</c>: one record per company, found by a field that is always 0, and
    /// created the first time <c>find</c> is called.
    /// </summary>
    public sealed class ParametersTableComponent : ElementComponent
    {
        private readonly string label;

        public ParametersTableComponent(D365Project project, string tableName, string label)
            : base(project, "Parameters table", tableName, typeof(AxTable))
        {
            this.label = label;
        }

        /// <summary>Why a model cannot have such a table, or null: it has to reference the package of the type of the key.</summary>
        public static string ProblemIn(ModelInfo model)
        {
            return ExtensionUtils.MissingReference(model, typeof(AxEdt), ParametersTables.KeyFieldType, "extended data type");
        }

        protected override void Write(ModelSaveInfo saveInfo)
        {
            var table = new AxTable
            {
                Name = Name,
                Label = label,
                TableGroup = TableGroup.Parameter,
                TableContents = TableContents.DefaultData,
                CacheLookup = RecordCacheLevel.Found,
                PrimaryIndex = ParametersTables.KeyField,
                ClusteredIndex = ParametersTables.KeyField,
                ReplacementKey = ParametersTables.KeyField,
            };

            table.AddField(KeyField());

            var index = new AxTableIndex { Name = ParametersTables.KeyField, AlternateKey = NoYes.Yes };
            index.Fields.Add(new AxTableIndexField { DataField = ParametersTables.KeyField });
            table.AddIndex(index);

            foreach (XppMethod method in ParametersTables.AllMethods(Name))
            {
                table.AddMethod(new AxMethod { Name = method.Name, Source = XppWriter.Method(method, 1) });
            }

            if (Exists) MetaModelUtils.MetaModelService.UpdateTable(table, saveInfo);
            else MetaModelUtils.MetaModelService.CreateTable(table, saveInfo);
        }

        /// <summary>The field of the key: the system fills it, users never see it.</summary>
        private static AxTableField KeyField()
        {
            var edt = MetadataSearch.Read<AxEdt>(ParametersTables.KeyFieldType)
                ?? throw new InvalidOperationException("Extended data type " + ParametersTables.KeyFieldType + " was not found.");

            var field = TableFieldTypes.Of(edt).Create(edt, ParametersTables.KeyField);
            field.AllowEdit = NoYes.No;
            field.AllowEditOnCreate = NoYes.No;
            field.Visible = NoYes.No;
            return field;
        }
    }
}
