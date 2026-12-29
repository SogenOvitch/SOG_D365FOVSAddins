using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using Microsoft.Dynamics.Framework.Tools.ProjectSupport;
using Microsoft.Dynamics.Framework.Tools.ProjectSystem;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    public class D365Project
    {
        public string Name => OAVSProject.Name;
        public OAVSProject OAVSProject { get; set; }
        public VSProjectNode VSProjectNode { get; set; }
        public D365ModelInfo ModelInfo { get; set; }

        /// <summary>Adds an element of the project's model to the project; one that is there already stays as it is.</summary>
        /// <param name="elementType">Its root metadata type: <c>typeof(AxEdt)</c>, not the class of the EDT.</param>
        public void AddElement(string name, Type elementType)
        {
            VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
            {
                new MetadataReference(name, elementType)
            });
        }

        /// <summary>
        /// The label files of the project's model, those the project holds first: the one to propose by default is
        /// the first.
        /// </summary>
        public List<D365LabelFile> LabelFilesOwnFirst()
        {
            var own = new HashSet<string>(ElementsOfType(VSProjectNode.FirstChild, typeof(AxLabelFile)), StringComparer.OrdinalIgnoreCase);

            // A stable sort: each group keeps the order of the model.
            return ModelInfo.LabelFiles
                .OrderBy(labelFile => labelFile.Languages.Any(language => own.Contains(language.AxLabelFile.Name)) ? 0 : 1)
                .ToList();
        }

        /// <summary>The names of the elements of that type at <paramref name="node"/>, after it, and in their folders.</summary>
        private static IEnumerable<string> ElementsOfType(HierarchyNode node, Type elementType)
        {
            for (; node != null; node = node.NextSibling)
            {
                var reference = (node as VSProjectFileNode)?.MetadataReference;
                if (reference != null && reference.MetadataType == elementType) yield return reference.Name;

                foreach (string name in ElementsOfType(node.FirstChild, elementType)) yield return name;
            }
        }
    }
}
