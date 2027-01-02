using D365Addins.SharedUtils;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System.Collections.Generic;
using System.Linq;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.CreateContractsFromJson
{
    /// <summary>Generates a data contract for each object of a JSON body or schema.</summary>
    internal sealed class SetupWizard : ElementWizard
    {
        private JsonPage _jsonPage;
        private ClassesPage _classesPage;

        protected override void BuildPages()
        {
            AddIntroPage("Create data contracts from JSON",
                "Use this wizard to generate the data contract classes of a JSON message, for a service you call or expose.",
                new[]
                {
                    "A project for the classes",
                    "An example of the JSON, or its schema",
                },
                new[]
                {
                    "One data contract class per object of the JSON, with a parm method per key",
                },
                new[]
                {
                    "Check the types the JSON does not tell, such as those of empty values: the wizard lists them",
                });

            AddNamePage("Class name", "The data contract of the whole message, such as MyOrderContract. The others are named after it.",
                typeof(AxClass), "A class", LabelRows.None);

            _jsonPage = new JsonPage();
            Pages.Add(_jsonPage);

            _classesPage = new ClassesPage { ClassNameCheck = NameCheck(typeof(AxClass), "A class") };
            _classesPage.Entered += (s, e) => _classesPage.Show(_jsonPage.Contracts, NamePage.TechnicalName.Trim());
            Pages.Add(_classesPage);

            AddReviewPage();
        }

        protected override List<Artifact> BuildArtifacts()
        {
            // The classes of the inner objects first: the others use them.
            return _jsonPage.Contracts.Build().Reverse()
                .Select(contract => new XppClassComponent(SelectedProject, "Data contract class", contract))
                .ToList<Artifact>();
        }
    }
}
