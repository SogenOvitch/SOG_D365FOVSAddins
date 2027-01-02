using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Creates a base enum in the project's model, or changes the label and the values of one that is there, and adds
    /// it to the project. One that is as asked for already is left as it is.
    /// </summary>
    public sealed class EnumComponent : Artifact
    {
        private readonly D365Project project;
        private readonly string label;
        private readonly bool isExtensible;
        private readonly EnumValuePlan plan;

        /// <param name="isExtensible">For one to create: whether other models can add values. Its values then have no fixed integers.</param>
        /// <param name="removed">The names of the values to take out of one that is there.</param>
        public EnumComponent(D365Project project, string name, string label, bool isExtensible,
                             IEnumerable<EnumValueSpec> values, IEnumerable<string> removed)
            : base("Base enum", name)
        {
            this.project = project;
            this.label = label;
            this.isExtensible = isExtensible;
            plan = new EnumValuePlan(values, removed, isNumbered: true);
            ExistingRule = ExistingArtifactRule.Keep;
        }

        public override bool CheckExists()
        {
            var existing = BaseEnums.Read(Name);
            return existing != null && existing.Label == label && plan.IsDone(existing.EnumValues);
        }

        public override Task GenerateAsync()
        {
            var axEnum = BaseEnums.Read(Name);
            bool created = axEnum == null;
            if (created)
            {
                // The two go together: Visual Studio sets one when the other changes.
                axEnum = new AxEnum
                {
                    Name = Name,
                    IsExtensible = isExtensible,
                    UseEnumValue = isExtensible ? NoYes.No : NoYes.Yes,
                };
            }

            ExtensionUtils.Change(axEnum, created, project.ModelInfo.AxModelInfo, x =>
            {
                x.Label = label;
                plan.Apply(x.EnumValues);
            });
            project.AddElement(Name, typeof(AxEnum));

            return Task.CompletedTask;
        }
    }
}
