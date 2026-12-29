using D365KnowledgeBase.XppCodeGen;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    /// <summary>A class described with the D365KnowledgeBase model.</summary>
    public abstract class XppClassComponent : ClassComponent
    {
        protected XppClassComponent(D365Project project, string artifactType, string className)
            : base(project, artifactType, className)
        {
        }

        protected abstract XppClass CreateXppClass();

        protected override AxClass CreateClass()
        {
            return AxClass.Deserialize(MetaModelUtils.CreateReader(AxClassXml.Build(CreateXppClass())));
        }
    }
}
