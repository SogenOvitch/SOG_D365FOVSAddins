using D365KnowledgeBase.XppCodeGen;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public class XppClassComponent : ClassComponent
    {
        public XppClass XppClass { get; protected set; }

        public XppClassComponent(D365Project project, string className, string name)
            : base(project, className, name)
        {
        }

        protected override AxClass CreateClass()
        {
            return AxClass.Deserialize(MetaModelUtils.CreateReader(AxClassXml.Build(XppClass)));
        }
    }
}
