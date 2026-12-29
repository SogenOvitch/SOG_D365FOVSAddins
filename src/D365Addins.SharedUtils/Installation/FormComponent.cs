using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public sealed class FormComponent : ElementComponent
    {
        private const string ClassDeclarationName = "classDeclaration";

        private readonly string caption;
        private readonly string tableName;

        public FormComponent(D365Project project, string formName, string caption, string tableName = null)
            : base(project, "Form", formName, typeof(AxForm))
        {
            this.caption = caption;
            this.tableName = tableName;
        }

        protected override void Write(ModelSaveInfo saveInfo)
        {
            var form = new AxForm()
            {
                Name = Name,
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
                Source = ClassDeclaration(Name),
            });

            if (!string.IsNullOrWhiteSpace(tableName))
            {
                form.AddDataSource(new AxFormDataSourceRoot()
                {
                    Name = tableName,
                    Table = tableName,
                });
            }

            if (Exists) MetaModelUtils.MetaModelService.UpdateForm(form, saveInfo);
            else MetaModelUtils.MetaModelService.CreateForm(form, saveInfo);
        }

        /// <summary>The class declaration Visual Studio gives a new form.</summary>
        private static string ClassDeclaration(string formName)
        {
            return "[Form]\r\npublic class " + formName + " extends FormRun\r\n{\r\n}";
        }
    }
}
