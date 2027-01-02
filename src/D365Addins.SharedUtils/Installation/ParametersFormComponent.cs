using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The form of a parameters table (<see cref="ParametersTableComponent"/>), such as <c>CustParameters</c>: it makes sure
    /// the record is there when it opens. With tabs it has the pattern Table of Contents; without any, its design is empty.
    /// </summary>
    public sealed class ParametersFormComponent : ElementComponent
    {
        private const string GeneralLabel = "@SYS2952";
        private const string NumberSequencesLabel = "@SYS26442";
        private const string NumberSequenceTable = "NumberSequenceTable";

        private readonly string caption;
        private readonly string tableName;

        public ParametersFormComponent(D365Project project, string formName, string caption, string tableName)
            : base(project, "Parameters form", formName, typeof(AxForm))
        {
            this.caption = caption;
            this.tableName = tableName;
        }

        /// <summary>Whether it has a General tab, for the fields of the table.</summary>
        public bool GeneralTab { get; set; }

        /// <summary>
        /// The value of the base enum <c>NumberSeqModule</c> whose number sequences the form lists in a tab; null for no
        /// such tab.
        /// </summary>
        public string NumberSequenceModule { get; set; }

        private bool HasNumberSequences => !string.IsNullOrEmpty(NumberSequenceModule);

        /// <summary>Why a form of a model cannot list number sequences, or null: it has to reference their package.</summary>
        public static string NumberSequencesProblemIn(ModelInfo model)
        {
            return ExtensionUtils.MissingReference(model, typeof(AxTable), ParametersForms.NumberSequenceDataSource, "table")
                ?? ExtensionUtils.MissingReference(model, typeof(AxClass), "NumberSeqApplicationModule", "class");
        }

        protected override void Write(ModelSaveInfo saveInfo)
        {
            var form = new AxForm { Name = Name, Design = Design() };

            XppClass code = ParametersForms.FormClass(Name, tableName, NumberSequenceModule);
            form.AddMethod(new AxMethod { Name = "classDeclaration", Source = XppWriter.Declaration(code).TrimEnd() });
            foreach (XppMethod method in code.Methods) form.AddMethod(MethodOf(method, 1));

            form.AddDataSource(SingleRecordDataSource(tableName));
            if (HasNumberSequences) form.AddDataSource(NumberSequences());

            if (Exists) MetaModelUtils.MetaModelService.UpdateForm(form, saveInfo);
            else MetaModelUtils.MetaModelService.CreateForm(form, saveInfo);
        }

        // ================= Data sources =================

        /// <summary>The user neither adds nor deletes its records.</summary>
        private static AxFormDataSourceRoot SingleRecordDataSource(string table)
        {
            return new AxFormDataSourceRoot
            {
                Name = table,
                Table = table,
                AllowCheck = NoYes.No,
                AllowCreate = NoYes.No,
                AllowDelete = NoYes.No,
                InsertAtEnd = NoYes.No,
                InsertIfEmpty = NoYes.No,
            };
        }

        private static AxFormDataSourceRoot NumberSequences()
        {
            var dataSource = SingleRecordDataSource(ParametersForms.NumberSequenceDataSource);
            dataSource.LinkType = DataSourceLinkType_ITxt.Passive;

            foreach (XppMethod method in ParametersForms.NumberSequenceDataSourceMethods()) dataSource.AddMethod(MethodOf(method, 2));

            var field = new AxFormDataSourceField { DataField = ParametersForms.NumberSequenceField };
            foreach (XppMethod method in ParametersForms.NumberSequenceFieldMethods()) field.AddMethod(MethodOf(method, 2));
            dataSource.Fields.Add(field);

            dataSource.ReferencedDataSources.Add(new AxFormDataSourceReferenced
            {
                Name = NumberSequenceTable,
                Table = NumberSequenceTable,
                JoinSource = ParametersForms.NumberSequenceDataSource,
                LinkType = DataSourceLinkType_ITxt.OuterJoin,
                JoinRelation = NumberSequenceTable,
            });
            return dataSource;
        }

        private static AxMethod MethodOf(XppMethod method, int depth)
        {
            return new AxMethod { Name = method.Name, Source = XppWriter.Method(method, depth) };
        }

        // ================= Design =================

        private AxFormDesign Design()
        {
            var design = new AxFormDesign { Caption = caption };
            // The pattern asks for a tab at least. Without any, the user chooses another one.
            if (!GeneralTab && !HasNumberSequences) return design;

            design.Pattern = "TableOfContents";
            design.PatternVersion = "1.1";
            design.Style = FormStyle.TableOfContents;
            design.HideToolbar = NoYes.Yes;
            design.StatusBarStyle = StatusBarStyle.Simple;
            design.WindowResize = WindowResize_ITxt.Dynamic;
            design.TitleDataSource = tableName;

            var tab = new AxFormTabControl { Name = "Tab", Style = TabStyle.VerticalTabs };
            design.AddControl(tab);

            if (GeneralTab) tab.AddControl(TabPage("General", GeneralLabel, tableName, GeneralBody()));
            if (HasNumberSequences)
            {
                tab.AddControl(TabPage("NumberSequences", NumberSequencesLabel, ParametersForms.NumberSequenceDataSource, NumberSequencesBody()));
            }
            return design;
        }

        /// <summary>A tab as the pattern wants it: its title, then its content.</summary>
        private static AxFormTabPageControl TabPage(string name, string label, string dataSource, AxFormGroupControl body)
        {
            var title = new AxFormGroupControl
            {
                Name = name + "Title",
                Skip = NoYes.Yes,
                WidthMode = FormWidthHeightMode.SizeToAvailable,
                AllowUserSetup = AllowUserSetup_ITxt.No,
                FrameType = FrameType_ITxt.None,
                Style = GroupStyle.TOCTitleContainer,
            };
            title.AddControl(new AxFormStaticTextControl
            {
                Name = name + "TitleText",
                Skip = NoYes.Yes,
                WidthMode = FormWidthHeightMode.SizeToAvailable,
                Style = StaticTextStyle.MainInstruction,
                Text = label,
            });

            body.Name = name + "Body";
            body.HeightMode = FormWidthHeightMode.SizeToAvailable;
            body.WidthMode = FormWidthHeightMode.SizeToAvailable;
            body.FrameType = FrameType_ITxt.None;

            var page = new AxFormTabPageControl { Name = name + "TabPage", Caption = label, DataSource = dataSource };
            page.AddControl(title);
            page.AddControl(body);
            return page;
        }

        /// <summary>Empty: the user puts the fields there.</summary>
        private static AxFormGroupControl GeneralBody()
        {
            return new AxFormGroupControl { Pattern = "FieldsFieldGroups", PatternVersion = "1.1", ColumnsMode = FormColumnsMode.Fill };
        }

        private static AxFormGroupControl NumberSequencesBody()
        {
            const string dataSource = ParametersForms.NumberSequenceDataSource;
            const string idControl = dataSource + "_" + ParametersForms.NumberSequenceField;

            var numberSequence = new AxFormReferenceGroupControl
            {
                Name = idControl,
                DataSource = dataSource,
                ReferenceField = ParametersForms.NumberSequenceField,
            };
            // No field: the path is enough, and the compiler refuses a field here.
            numberSequence.AddControl(new AxFormStringControl { Name = idControl + "_NumberSequence", DataRelationPath = NumberSequenceTable });

            var grid = new AxFormGridControl
            {
                Name = "NumberSequencesGrid",
                DataSource = dataSource,
                MultiSelect = NoYes.No,
                ShowRowLabels = NoYes.No,
                Style = GridStyle.Tabular,
            };
            // Display methods of the table: the data type, and the one it shares its number sequence with.
            grid.AddControl(LabelControl("referenceLabel"));
            grid.AddControl(numberSequence);
            grid.AddControl(new AxFormCheckBoxControl { Name = dataSource + "_AllowSameAs", DataSource = dataSource, DataField = "AllowSameAs" });

            var sameAs = LabelControl(ParametersForms.SameAsLabelControl);
            sameAs.AutoDeclaration = NoYes.Yes;
            grid.AddControl(sameAs);

            var body = new AxFormGroupControl { Pattern = "ToolbarList", PatternVersion = "1.2" };
            body.AddControl(grid);
            return body;
        }

        private static AxFormStringControl LabelControl(string displayMethod)
        {
            return new AxFormStringControl
            {
                Name = displayMethod,
                DataSource = ParametersForms.NumberSequenceDataSource,
                DataMethod = displayMethod,
                AllowEdit = NoYes.No,
                Skip = NoYes.Yes,
            };
        }
    }
}
