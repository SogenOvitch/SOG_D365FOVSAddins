using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using D365Addins.SharedUtils;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace D365Addins.SharedUtils
{
    public sealed class TableComponent : WizardKit.Templates.InstallationComponent
    {
        private readonly D365Project project;
        private readonly string tableName;
        private readonly TableType tableType;
        private readonly string label;

        public TableComponent(D365Project project, string tableName, TableType tableType, string label)
            : base("Table " + tableName)
        {
            this.project = project;
            this.tableName = tableName;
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

        public override async Task InstallAsync()
        {
            var table = MetaModelUtils.MetaModelService.GetTable(tableName);

            if (table == null)
            {
                table = new AxTable()
                {
                    Name = tableName,
                    TableType = tableType,
                    Label = label,
                };
                var modelSaveInfo = new ModelSaveInfo(project.ModelInfo.AxModelInfo);

                MetaModelUtils.MetaModelService.CreateTable(table, modelSaveInfo);
            }

            project.VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
            {
                new MetadataReference(table.Name, table.GetType())
            });
        }
    }
}
