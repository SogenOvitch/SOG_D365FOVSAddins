using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Checks a name typed on a wizard page against the metadata, for the page's name check
    /// (<see cref="WizardKit.Templates.MetadataPage.TechnicalNameCheck"/> and the like).
    /// </summary>
    public static class ElementNameCheck
    {
        /// <summary>
        /// A check that refuses the name of an element of another model than the project's: it cannot be generated
        /// there. One of the project's own model passes: the wizard's last page offers to overwrite it.
        /// </summary>
        /// <param name="project">Gives the project chosen, asked at each check.</param>
        /// <param name="elementType">The root metadata type: <c>typeof(AxClass)</c>...</param>
        /// <param name="description">The kind of element, with its article, to begin a sentence: "A class".</param>
        /// <param name="otherNames">
        /// The names the wizard gives other elements of that type, on pages before this one: two cannot be the same.
        /// </param>
        public static Func<string, string> For(Func<D365Project> project, Type elementType, string description,
                                               params Func<string>[] otherNames)
        {
            return name =>
            {
                if (otherNames.Any(other => string.Equals(other(), name, StringComparison.OrdinalIgnoreCase)))
                {
                    return description + " of this wizard already has this name. Enter another one.";
                }
                return TakenElsewhere(name, project()?.ModelInfo.AxModelInfo, elementType, description);
            };
        }

        /// <summary>The message for a name that another model or the kernel has, or null.</summary>
        private static string TakenElsewhere(string name, ModelInfo model, Type elementType, string description)
        {
            if (model == null || !MetadataSearch.Exists(name, elementType)) return null;

            var models = MetadataSearch.ModelsOf(name, elementType);
            if (models.Any(x => string.Equals(x.Name, model.Name, StringComparison.OrdinalIgnoreCase))) return null;

            return description + " with this name already exists in " +
                (models.Count == 0 ? "the system" : "model " + string.Join(", ", models.Select(x => x.DisplayName))) +
                ". Enter another name.";
        }
    }
}
