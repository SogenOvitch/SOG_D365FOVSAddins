using D365Addins.SharedUtils;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class FormComponent : InstallationComponent
    {
        private const string ClassDeclarationName = "classDeclaration";

        private readonly D365Project project;
        private readonly string formName;
        private readonly string caption;
        private readonly string tableName;

        public FormComponent(D365Project project, string formName, string caption, string tableName = null)
            : base("Form " + formName)
        {
            this.project = project;
            this.formName = formName;
            this.caption = caption;
            this.tableName = tableName;
        }

        public override async Task InstallAsync()
        {
            var form = MetaModelUtils.MetaModelService.GetForm(formName);

            if (form == null)
            {
                form = new AxForm()
                {
                    Name = formName,
                    Design = new AxFormDesign()
                    {
                        Caption = caption,
                    }
                };

                // The compiler refuses a form without it ("The 'classDeclaration' is missing from element ...").
                // The designer adds it to every new form (FormAddRule); an AxForm built in code has none.
                form.AddMethod(new AxMethod()
                {
                    Name = ClassDeclarationName,
                    Source = ClassDeclaration(formName),
                });

                if (!string.IsNullOrWhiteSpace(tableName))
                {
                    form.AddDataSource(new AxFormDataSourceRoot()
                    {
                        Name = tableName,
                        Table = tableName,
                    });
                }

                var modelSaveInfo = new ModelSaveInfo(project.ModelInfo.AxModelInfo);

                MetaModelUtils.MetaModelService.CreateForm(form, modelSaveInfo);
            }

            project.VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
            {
                new MetadataReference(form.Name, form.GetType())
            });
        }

        /// <summary>The class declaration Visual Studio gives a new form.</summary>
        private static string ClassDeclaration(string formName)
        {
            return "[Form]\r\npublic class " + formName + " extends FormRun\r\n{\r\n}";
        }
    }
}
