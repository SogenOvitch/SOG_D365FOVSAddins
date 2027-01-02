using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Adds values to an enum of another model, in an extension in the project's model, which is created or changed,
    /// then added to the project. One that is as asked for already is left as it is.
    /// </summary>
    public sealed class EnumExtensionComponent : Artifact
    {
        private readonly D365Project project;
        private readonly EnumValuePlan plan;

        /// <param name="extensionName">The extension of the project's model, or the one to create: <see cref="EnumTarget.ExtensionName"/>.</param>
        /// <param name="removed">The names of the values to take out of the extension.</param>
        public EnumExtensionComponent(D365Project project, string extensionName,
                                      IEnumerable<EnumValueSpec> values, IEnumerable<string> removed)
            : base("Enum extension", extensionName)
        {
            this.project = project;
            plan = new EnumValuePlan(values, removed, isNumbered: false);
            ExistingRule = ExistingArtifactRule.Keep;
        }

        public override bool CheckExists()
        {
            var existing = MetadataSearch.Read<AxEnumExtension>(Name);
            return existing != null && plan.IsDone(existing.EnumValues);
        }

        public override Task GenerateAsync()
        {
            var existing = MetadataSearch.Read<AxEnumExtension>(Name);
            ExtensionUtils.Change(existing ?? new AxEnumExtension { Name = Name }, existing == null, project.ModelInfo.AxModelInfo,
                x => plan.Apply(x.EnumValues));
            project.AddElement(Name, typeof(AxEnumExtension));

            return Task.CompletedTask;
        }
    }
}
