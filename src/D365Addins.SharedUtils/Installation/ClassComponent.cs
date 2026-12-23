using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public class ClassComponent : InstallationComponent
    {
        public AxClass AxClass { get; protected set; }

        protected readonly D365Project project;
        protected readonly string className;

        public ClassComponent(D365Project project, string className, string name)
            : base(name)
        {
            this.project = project;
            this.className = className;
        }

        protected virtual AxClass CreateClass()
        {
            return null;
        }

        public override async Task InstallAsync()
        {
            AxClass = MetaModelUtils.MetaModelService.GetClass(className);

            if (AxClass != null)
            {
                MarkSuccess("Class " + className + " already exists.");
            }
            else
            {
                AxClass = CreateClass();

                if (AxClass != null)
                {
                    // Without it the report designer sees a class with no attributes: no data set, no contract parameter.
                    XppCompilerMetadata.Populate(AxClass, MetaModelUtils.MetadataProvider);

                    var modelSaveInfo = new ModelSaveInfo(project.ModelInfo.AxModelInfo);

                    MetaModelUtils.MetaModelService.CreateClass(AxClass, modelSaveInfo);

                    MarkSuccess("Generated " + className + ".");
                }
                else
                {
                    MarkError("CreateClass for " + className + " returned null.");
                }
            }

            project.VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
            {
                new MetadataReference(AxClass.Name, AxClass.GetType())
            });
        }
    }
}
