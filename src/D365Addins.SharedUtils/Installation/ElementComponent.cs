using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// One metadata element a wizard generates in the project's model, and adds to the project. One that exists is
    /// written over only when the user asks for it on the wizard's last page.
    /// </summary>
    public abstract class ElementComponent : Artifact
    {
        private readonly Type elementType;
        protected readonly D365Project project;

        /// <param name="artifactType">What it is, for the user to read, such as "Output menu item".</param>
        /// <param name="elementType">Its root metadata type: <c>typeof(AxClass)</c>, <c>typeof(AxEdt)</c>...</param>
        protected ElementComponent(D365Project project, string artifactType, string name, Type elementType)
            : base(artifactType, name)
        {
            this.project = project;
            this.elementType = elementType;
        }

        /// <summary>In any model: the pages refuse a name taken in another one (<see cref="ElementNameCheck"/>).</summary>
        public override bool CheckExists()
        {
            return MetadataSearch.Exists(Name, elementType);
        }

        public override Task GenerateAsync()
        {
            Write(new ModelSaveInfo(project.ModelInfo.AxModelInfo));
            project.AddElement(Name, elementType);

            return Task.CompletedTask;
        }

        /// <summary>
        /// Saves the element: created, or updated when <see cref="Artifact.Exists"/> is true. Throws when it cannot
        /// be done.
        /// </summary>
        protected abstract void Write(ModelSaveInfo saveInfo);
    }
}
