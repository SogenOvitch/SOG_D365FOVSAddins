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

        private LabelSearchEngine labels;

        /// <summary>The labels of every model, for the lookups and the checks of all the pages.</summary>
        protected LabelSearchEngine Labels => labels ?? (labels = new LabelSearchEngine());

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
        /// <param name="labelRows">
        /// The rows about the label to put on it. The wizard places the others on a later page
        /// (<see cref="NameProjectLabelPage.LabelFields"/>). With none, there is no label file to choose, and the label
        /// has to exist: <see cref="Label()"/> is then of no use, <see cref="LabelReference"/> still is.
        /// </param>
        protected NameProjectLabelPage AddNamePage(string nameCaption, string nameHint, Type elementType, string description,
                                                   LabelRows labelRows = LabelRows.All)
        {
            NamePage = new NameProjectLabelPage(nameCaption, labelRows)
            {
                ProjectDisplayMember = "Name",
                LabelFileDisplayMember = "LabelFileId",
                DataSource = new LabelDataSource(Labels),
                NoLabelFileMessage = LabelDataSource.NoLabelFileMessage,
                TechnicalNameCheck = NameCheck(elementType, description),
            };
            NamePage.SetFieldHint(NamePage.TechnicalNameBox, nameHint);
            NamePage.SetFieldHint(NamePage.ProjectBox,
                "By default, the project you right-clicked, or the startup project of the solution.");
            NamePage.SetProjects(MetaModelUtils.Projects);
            NamePage.SelectedProject = MetaModelUtils.PreferredProject;
            Lookups.Attach(NamePage.LabelIdBox, LabelLookup());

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

            page.LabelTextOf = Labels.TextOf;
            page.LabelIdOfType = DataTypeLabels.ReferenceOf;
            page.ShowLabels = true;
            Lookups.Attach(page.Grid, page.LabelIdColumn, LabelLookup());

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

        /// <summary>The label lookup, for a field or a column.</summary>
        protected LabelLookupProvider LabelLookup()
        {
            return new LabelLookupProvider(Labels, Labels.Languages, () => Labels.FindLanguage(NameProjectLabelPage.PrimaryLanguage));
        }

        /// <summary>
        /// A security privilege to name, for a <see cref="MenuItemFieldSet"/>, with a label of its own: the ID of the label
        /// chosen and its texts, each with a suffix, until the user writes others.
        /// </summary>
        /// <param name="suffix">Ends the name of the privilege and the ID of its label.</param>
        /// <param name="textSuffix">Ends the texts of its label. Of no use when the label has to exist.</param>
        protected PrivilegeField Privilege(string suffix, string hint, string textSuffix = null,
                                           string caption = "Security privilege name", string labelCaption = "Privilege label")
        {
            // One that has to exist is for the user to find: nothing tells its ID.
            var label = new CompanionLabel(NamePage.LabelFields, labelCaption,
                NamePage.LabelFields.MustExist ? null : suffix, textSuffix);
            // It is created in the label file chosen: not named after a label of another file, but after the element.
            if (!NamePage.LabelFields.MustExist) label.MainId = () => OwnIdOf(NamePage.LabelId) ?? NamePage.TechnicalName;
            Lookups.Attach(label.LabelIdBox, LabelLookup());

            return new PrivilegeField(suffix, caption, hint) { Label = label };
        }

        /// <summary>The ID of a label in the label file chosen; null when it is one of another file.</summary>
        private string OwnIdOf(string labelId)
        {
            return D365KnowledgeBase.Labels.LabelReference.IsReference(labelId) ? SelectedLabelFile?.IdOf(labelId) : labelId;
        }

        /// <summary>Reference to the label chosen.</summary>
        protected string LabelReference()
        {
            return ReferenceTo(NamePage.LabelId);
        }

        /// <summary>Reference to the label of a privilege.</summary>
        protected string LabelReference(PrivilegeField privilege)
        {
            return ReferenceTo(privilege.Label.LabelId);
        }

        private string ReferenceTo(string labelId)
        {
            string ownId = OwnIdOf(labelId);
            return ownId == null ? labelId : SelectedLabelFile.Reference(ownId);
        }

        /// <summary>The label chosen.</summary>
        protected LabelComponent Label()
        {
            return Label(NamePage.LabelId, NamePage.Languages, NamePage.LabelDescription);
        }

        /// <summary>The label of a privilege.</summary>
        protected LabelComponent Label(PrivilegeField privilege)
        {
            return Label(privilege.Label.LabelId, privilege.Label.Texts, privilege.Label.LabelDescription);
        }

        private LabelComponent Label(string labelId, IEnumerable<LanguageEntry> texts, string description)
        {
            string ownId = OwnIdOf(labelId);
            return ownId == null
                ? new LabelComponent(labelId)
                : new LabelComponent(SelectedProject, SelectedLabelFile, ownId, texts, description);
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
