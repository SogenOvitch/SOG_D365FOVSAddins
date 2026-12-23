using D365KnowledgeBase.XppCodeGen;

using Microsoft.Dynamics.AX.Metadata.Core.Collections;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Reports;
using Microsoft.Dynamics.Framework.Tools.ProjectSystem;

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;

using D365KnowledgeBase.Reports;
using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class SSRSReportComponent : InstallationComponent
    {
        public AxReport AxReport { get; private set; }

        private readonly D365Project project;
        private readonly string reportName;
        private readonly string dpClass;
        private readonly BindingList<DataProviderProperty> dpProperties;
        private readonly BindingList<DataContractProperty> contractProperties;

        public SSRSReportComponent(D365Project project, string reportName, string dpClass, BindingList<DataProviderProperty> dpProperties, BindingList<DataContractProperty> contractProperties)
            : base("SSRS report " + reportName)
        {
            this.project = project;
            this.reportName = reportName;
            this.dpClass = dpClass;
            this.dpProperties = dpProperties;
            this.contractProperties = contractProperties;
        }

        public override async Task InstallAsync()
        {
            AxReport = MetaModelUtils.MetaModelService.GetReport(reportName);

            if (AxReport != null)
            {
                MarkSuccess("Report " + reportName + " already exists.");
            }
            else
            {
                var modelSaveInfo = new ModelSaveInfo(project.ModelInfo.AxModelInfo);

                AxReport = new AxReport()
                {
                    Name = reportName,
                    DataSets = new KeyedObjectCollection<AxReportDataSet>(dpProperties.Select(dpProperty => new AxReportDataSet()
                    {
                        Name = XppNaming.ToPascalCase(dpProperty.Name),
                        DynamicFilters = false,
                        DataSourceType = Microsoft.Dynamics.AX.Metadata.Core.MetaModel.DataSourceType.ReportDataProvider,
                        Query = $"SELECT * FROM {dpClass}.{XppNaming.ToPascalCase(dpProperty.Name)}",
                    })),
                    Designs = new KeyedObjectCollection<AxReportDesign>(new AxReportDesign[]
                    {
                        new AxReportPrecisionDesign()
                        {
                            Name = "Report",
                        }
                    }),
                    DefaultParameterGroup = new AxReportParameterGroup()
                    {
                        Name = "Parameters",
                    },
                };

                AxReport = ReportRefresher.WithRefreshedDataSets(AxReport, MetaModelUtils.ServiceProvider);

                foreach (var parameterBase in AxReport.DefaultParameterGroup.ReportParameterBases)
                {
                    if (parameterBase is AxReportParameter parameter)
                    {
                        var contractProperty = contractProperties.FirstOrDefault(property => parameter.Name.EndsWith(XppNaming.ToPascalCase(property.Name)));

                        if (contractProperty != null)
                        {
                            parameter.UserVisibility =
                                contractProperty.Visible ?
                                Microsoft.Dynamics.AX.Metadata.Core.MetaModel.ParameterVisibility.Visible :
                                Microsoft.Dynamics.AX.Metadata.Core.MetaModel.ParameterVisibility.Hidden;
                        }
                    }
                }

                MetaModelUtils.MetaModelService.CreateReport(AxReport, modelSaveInfo);

                var design = AxReport.Designs.OfType<AxReportPrecisionDesign>().First();

                // 1. The text Visual Studio would store on Ctrl+S. From an empty Text: the 2008 skeleton (empty body, Letter page)
                //    plus the data sources, datasets and parameters of the report.
                design.Text = PrecisionDesignText.Generate(AxReport, design, project.ModelInfo.AxModelInfo);

                // 2. The XmlDocument to edit comes from the design; it goes back the same way.
                XmlDocument rdl = PrecisionDesignText.Load(design);
                // Where and how TestReport's textbox ended up after being arranged in the report designer.
                var title = new RdlTextbox("Textbox1", "Created via Addin")
                {
                    Top = "0.58333in",
                    Left = "2.42708in",
                    Height = "0.70833in",
                    Width = "4.17083in",
                    TextStyle = { FontSize = "30pt", Bold = true },
                };
                title.AddTo(rdl);
                PrecisionDesignText.Save(design, rdl);

                MetaModelUtils.MetaModelService.UpdateReport(AxReport, modelSaveInfo);

                MarkSuccess("Generated " + reportName + ".");
            }

            project.VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
            {
                new MetadataReference(AxReport.Name, AxReport.GetType())
            });
        }
    }
}
