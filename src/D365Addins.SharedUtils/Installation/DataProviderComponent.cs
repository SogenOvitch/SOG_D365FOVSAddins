using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using System.Collections.Generic;
using System.Linq;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public sealed class DataProviderComponent : XppClassComponent
    {
        private readonly string contractClass;
        private readonly IEnumerable<DataProviderProperty> properties;
        private readonly string query;

        /// <param name="query">The query the report data is filtered with, or null/empty for none.</param>
        public DataProviderComponent(D365Project project, string className, string contractClass, IEnumerable<DataProviderProperty> properties, string query = null)
            : base(project, "Data provider class", className)
        {
            this.contractClass = contractClass;
            this.properties = properties;
            this.query = query;
        }

        protected override XppClass CreateXppClass()
        {
            return DataProviders.Ssrs(className, contractClass, properties.Select(property =>
                new XppMember(property.Type, property.Name)
            ), query, true);
        }
    }
}
