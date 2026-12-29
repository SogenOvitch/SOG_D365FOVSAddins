using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// A wizard that generates metadata elements in a project: the pages such wizards share, with their checks
    /// against the metadata. A wizard puts its pages together in <see cref="WizardControl.BuildPages"/> with the
    /// Add...Page methods, and says what to generate in <see cref="BuildArtifacts"/>.
    /// </summary>
    [DesignerCategory("Code")]
    public abstract class ElementWizard : WizardControl
    {
        /// <summary>The pages that name a class, in order: a class cannot take the name of one before it.</summary>
        private readonly List<MetadataPage> classPages = new List<MetadataPage>();

        protected NameProjectLabelPage NamePage { get; private set; }
        protected ReviewAndGeneratePage ReviewPage { get; private set; }

        protected D365Project SelectedProject => NamePage.SelectedProject as D365Project;
        protected D365LabelFile SelectedLabelFile => NamePage.SelectedLabelFile as D365LabelFile;

        /// <summary>Runs the wizard in a window of that title. Call MetaModelUtils.Init first.</summary>
        public void RunDialog(string title, Icon icon = null)
        {
            MetaModelUtils.CheckThrowAllowedProjects();
            WizardWindow.Run(this, title, icon);
        }

        /// <summary>What to generate, in order, from what the pages collected.</summary>
        protected abstract List<Artifact> BuildArtifacts();

        // ================= Pages =================

        /// <summary>The first page: what the wizard is for. The user can have it skipped from the next time on.</summary>
        protected BeforeYouBeginPage AddIntroPage(string title, string purpose, string[] needs, string[] creates, string[] afterwards = null)
        {
            var page = new BeforeYouBeginPage(title, purpose);
            page.AddSection("What you need before you start", needs);
            page.AddSection("What will be created", creates);
            if (afterwards != null) page.AddSection("What you will do afterwards", afterwards);
            page.RememberIn(new WizardPreferences(PreferencesPath), GetType().FullName);

            Pages.Add(page);
            return page;
        }

        /// <summary>The name, project and label page.</summary>
        /// <param name="nameCaption">Such as "Report name".</param>
        /// <param name="elementType">The root metadata type of the element the name is for.</param>
        /// <param name="description">The kind of element, with its article, to begin a sentence: "An SSRS report".</param>
        protected NameProjectLabelPage AddNamePage(string nameCaption, string nameHint, Type elementType, string description)
        {
            NamePage = new NameProjectLabelPage(nameCaption)
            {
                ProjectDisplayMember = "Name",
                LabelFileDisplayMember = "LabelFileId",
                DataSource = new LabelDataSource(),
                NoLabelFileMessage = LabelDataSource.NoLabelFileMessage,
                TechnicalNameCheck = NameCheck(elementType, description),
            };
            NamePage.SetFieldHint(NamePage.TechnicalNameBox, nameHint);
            NamePage.SetFieldHint(NamePage.ProjectBox,
                "By default, the project you right-clicked, or the startup project of the solution.");
            NamePage.SetProjects(MetaModelUtils.Projects);
            NamePage.SelectedProject = MetaModelUtils.PreferredProject;

            Pages.Add(NamePage);
            return NamePage;
        }

        /// <summary>A page that names a class and has nothing else, unless the wizard adds rows to it.</summary>
        protected ClassPage AddClassPage(string caption, string description, string suffix)
        {
            return AddClassPage(new ClassPage { Caption = caption, Description = description }, suffix);
        }

        /// <summary>
        /// Adds a page that names a class: suggested from the first page's name with <paramref name="suffix"/>, and
        /// refused when another model has it.
        /// </summary>
        protected TPage AddClassPage<TPage>(TPage page, string suffix) where TPage : MetadataPage
        {
            page.Entered += (s, e) => page.SuggestClassName(NamePage.TechnicalName, suffix);
            page.TechnicalNameCheck = ElementNameCheck.For(() => SelectedProject, typeof(Microsoft.Dynamics.AX.Metadata.MetaModel.AxClass),
                "A class", classPages.Select(other => new Func<string>(() => other.TechnicalName)).ToArray());

            classPages.Add(page);
            Pages.Add(page);
            return page;
        }

        /// <summary>
        /// Adds a data contract page: its class name as <see cref="AddClassPage{TPage}"/> does, and variables whose types
        /// and labels have a lookup and must exist. A type that carries a label proposes it.
        /// </summary>
        protected DataContractPage AddContractPage(DataContractPage page, string suffix)
        {
            AddClassPage(page, suffix);

            Lookups.Attach(page.Grid, page.TypeColumn, new DataTypeLookupProvider(new DataTypeSearchEngine()));
            page.Leaving += (s, e) => MetaModelUtils.CheckTypes(e, page, MetaModelUtils.IsDataType,
                                                                "a base type, an extended data type or a base enum");

            var labels = new LabelSearchEngine();
            page.LabelTextOf = labels.TextOf;
            page.LabelIdOfType = DataTypeLabels.ReferenceOf;
            page.ShowLabels = true;
            Lookups.Attach(page.Grid, page.LabelIdColumn, new LabelLookupProvider(labels, labels.Languages,
                () => labels.FindLanguage(NameProjectLabelPage.PrimaryLanguage)));

            return page;
        }

        /// <summary>The last page, which lists the artifacts and generates them.</summary>
        protected ReviewAndGeneratePage AddReviewPage()
        {
            ReviewPage = new ReviewAndGeneratePage();
            ReviewPage.Entered += (s, e) =>
            {
                ReviewPage.ProjectName = SelectedProject.Name;
                ReviewPage.ModelName = SelectedProject.ModelInfo.Name;
                ReviewPage.SetArtifacts(BuildArtifacts());
            };

            Pages.Add(ReviewPage);
            return ReviewPage;
        }

        // ================= Building blocks =================

        /// <summary>A check for a name field: see <see cref="ElementNameCheck"/>.</summary>
        protected Func<string, string> NameCheck(Type elementType, string description)
        {
            return ElementNameCheck.For(() => SelectedProject, elementType, description);
        }

        /// <summary>Reference to the label of the first page, or to one named after it with a suffix.</summary>
        protected string LabelReference(string suffix = null)
        {
            return SelectedLabelFile.Reference(NamePage.LabelId + suffix);
        }

        /// <summary>The label of the first page.</summary>
        protected LabelComponent Label()
        {
            return new LabelComponent(SelectedProject, SelectedLabelFile, NamePage.LabelId, NamePage.Languages, NamePage.LabelDescription);
        }

        /// <summary>
        /// A label named after the one of the first page with <paramref name="idSuffix"/>, its texts followed by
        /// <paramref name="textSuffix"/>.
        /// </summary>
        protected LabelComponent Label(string idSuffix, string textSuffix)
        {
            return new LabelComponent(SelectedProject, SelectedLabelFile, NamePage.LabelId + idSuffix,
                NamePage.LanguagesWithConcat(suffix: textSuffix), NamePage.LabelDescription);
        }

        /// <summary>Per user, under the name of the product the add-ins are branded with.</summary>
        private static string PreferencesPath
        {
            get
            {
                string product = typeof(ElementWizard).Assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    string.IsNullOrWhiteSpace(product) ? "D365Addins" : product, "wizards.txt");
            }
        }
    }
}
