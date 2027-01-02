using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The search behind the lookup of a part of a form: its data sources, their fields or its controls. An empty search gives
    /// them all. Hand it to an <see cref="ElementLookupProvider"/>.
    /// </summary>
    public sealed class FormPartSearchEngine : ISearchEngine<SearchQuery, ElementSearchResult>
    {
        private readonly Func<string> formName;
        private readonly Func<XppElementKind> kind;

        /// <param name="formName">Gives the name of the form, asked at each search.</param>
        /// <param name="kind">Gives the kind of part to list, asked at each search.</param>
        public FormPartSearchEngine(Func<string> formName, Func<XppElementKind> kind)
        {
            this.formName = formName;
            this.kind = kind;
        }

        public Task<IReadOnlyList<ElementSearchResult>> SearchAsync(SearchQuery query)
        {
            string text = query?.Text?.Trim() ?? string.Empty;
            string name = formName().Trim();

            // Read here: what an open designer has unsaved is not for another thread.
            var form = DesignerFile.ReadAsOpen<AxForm>(name)
                ?? throw new InvalidOperationException(name.Length == 0 ? "Enter the name of the form first." : "There is no form " + name + ".");

            IReadOnlyList<ElementSearchResult> parts = FormParts.Of(form, kind())
                .Where(x => x.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            return Task.FromResult(parts);
        }
    }
}
