using D365KnowledgeBase.XppCodeGen;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// A class described with the D365KnowledgeBase model. Give it the description, or derive from it to build the
    /// description when the class is generated.
    /// </summary>
    public class XppClassComponent : ClassComponent
    {
        private readonly XppClass xppClass;

        /// <param name="artifactType">What the class is, such as "Data contract class".</param>
        public XppClassComponent(D365Project project, string artifactType, XppClass xppClass)
            : base(project, artifactType, xppClass.Name)
        {
            this.xppClass = xppClass;
        }

        protected XppClassComponent(D365Project project, string artifactType, string className)
            : base(project, artifactType, className)
        {
        }

        protected virtual XppClass CreateXppClass()
        {
            return xppClass;
        }

        protected override AxClass CreateClass()
        {
            return AxClass.Deserialize(MetaModelUtils.CreateReader(AxClassXml.Build(CreateXppClass())));
        }
    }
}
