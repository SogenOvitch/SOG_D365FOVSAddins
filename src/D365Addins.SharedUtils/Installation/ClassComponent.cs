using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public abstract class ClassComponent : ElementComponent
    {
        public AxClass AxClass { get; private set; }

        protected readonly string className;

        /// <param name="artifactType">What the class is, such as "Controller class".</param>
        protected ClassComponent(D365Project project, string artifactType, string className)
            : base(project, artifactType, className, typeof(AxClass))
        {
            this.className = className;
        }

        protected abstract AxClass CreateClass();

        protected override void Write(ModelSaveInfo saveInfo)
        {
            AxClass = CreateClass();

            // Without it the report designer sees a class with no attributes: no data set, no contract parameter.
            XppCompilerMetadata.Populate(AxClass, MetaModelUtils.MetadataProvider);

            if (Exists) MetaModelUtils.MetaModelService.UpdateClass(AxClass, saveInfo);
            else MetaModelUtils.MetaModelService.CreateClass(AxClass, saveInfo);
        }
    }
}
