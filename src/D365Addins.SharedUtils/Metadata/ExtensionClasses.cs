using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>The extension classes of a model: those with <c>[ExtensionOf(...)]</c>, whose methods wrap others.</summary>
    public static class ExtensionClasses
    {
        /// <summary>What the name of an extension class ends with: the compiler requires it.</summary>
        public const string Suffix = "_Extension";

        /// <summary>The classes of the model that extend the target, by name.</summary>
        public static IReadOnlyList<string> Find(ExtensionTarget target, ModelInfo model)
        {
            return MetaModelUtils.MetadataProvider.Classes.ListObjectsForModel(model.Name)
                .Where(x => x.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase))
                .Where(x => target.IsExtendedBy(MetadataSearch.Read<AxClass>(x)?.Declaration))
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
