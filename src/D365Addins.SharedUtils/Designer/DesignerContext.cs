using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The node a designer add-in was started on, with the document of that designer: an element, such as a form or a
    /// menu, or an extension of one. Kept so that a wizard can put a reference to what it creates there.
    /// </summary>
    /// <remarks>
    /// The document mostly comes from <see cref="IElementDefinition.RootElement"/>, the root the designer's store keeps
    /// (its <c>RootElementId</c>): in an extension designer it is the extension, even for a node of the base element.
    /// Known by name and type here, as a node may know no root (a collection such as Fields).
    /// </remarks>
    public abstract class DesignerContext : IDesignerTarget
    {
        protected DesignerContext(string rootName, Type rootType, string baseName, IEnumerable<ModelInfo> rootModels)
        {
            RootName = rootName ?? throw new ArgumentNullException(nameof(rootName));
            RootType = rootType ?? throw new ArgumentNullException(nameof(rootType));
            BaseName = baseName;
            RootModels = (rootModels ?? Enumerable.Empty<ModelInfo>()).ToList();
        }

        /// <summary>The name of the designer's document.</summary>
        public string RootName { get; }

        /// <summary>The metadata type to reference the document by, e.g. to add it to a project: AxForm, AxMenuExtension...</summary>
        public Type RootType { get; }

        public abstract bool IsExtension { get; }

        /// <summary>The element itself, or the one the extension extends.</summary>
        public string BaseName { get; }

        /// <summary>The models the document is in.</summary>
        public IReadOnlyList<ModelInfo> RootModels { get; }

        public abstract string Caption { get; }

        public abstract string DisplayText { get; }

        public abstract string CannotAddReason(ModelInfo model);

        /// <summary>Whether the document is in <paramref name="model"/>, and so can be edited for it.</summary>
        public bool BelongsTo(ModelInfo model)
        {
            return model != null &&
                RootModels.Any(x => string.Equals(x.Name, model.Name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Saves the designer's document, as its File > Save would.</summary>
        public void SaveDesigner()
        {
            var document = DesignerDocuments.Find(RootName, RootType);

            if (document == null)
            {
                throw new InvalidOperationException("Added in the designer of " + RootName +
                    ", but its window was not found to save it: save it yourself.");
            }
            document.Save();
        }
    }
}
