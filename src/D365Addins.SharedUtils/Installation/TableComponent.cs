using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public sealed class TableComponent : ElementComponent
    {
        private readonly TableType tableType;
        private readonly string label;

        public TableComponent(D365Project project, string tableName, TableType tableType, string label)
            : base(project, "Table", tableName, typeof(AxTable))
        {
            this.tableType = tableType;
            this.label = label;
        }

        public TableComponent(D365Project project, string tableName, WizardKit.Templates.TableType tableType, string label)
            : this(project, tableName,
                  tableType == WizardKit.Templates.TableType.Regular ? TableType.Regular :
                  tableType == WizardKit.Templates.TableType.TempDB ? TableType.TempDB :
                  tableType == WizardKit.Templates.TableType.InMemory ? TableType.InMemory :
                  TableType.Regular
                  , label)
        {
        }

        protected override void Write(ModelSaveInfo saveInfo)
        {
            var table = new AxTable()
            {
                Name = Name,
                TableType = tableType,
                Label = label,
            };

            if (Exists) MetaModelUtils.MetaModelService.UpdateTable(table, saveInfo);
            else MetaModelUtils.MetaModelService.CreateTable(table, saveInfo);
        }
    }
}
