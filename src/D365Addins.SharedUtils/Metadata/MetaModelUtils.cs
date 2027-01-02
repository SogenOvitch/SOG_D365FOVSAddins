using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Patterns;
using Microsoft.Dynamics.AX.Metadata.Providers;
using Microsoft.Dynamics.AX.Metadata.Service;
using Microsoft.Dynamics.AX.Metadata.Storage;
using Microsoft.Dynamics.Framework.Tools.Core;
using Microsoft.Dynamics.Framework.Tools.Core.Configuration;
using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.BaseTypes;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Menus;
using Microsoft.Dynamics.Framework.Tools.ProjectSystem;

// Core has one too.
using IRootElement = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.IRootElement;

using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.IO;
using System.Linq;
using System.Xml;

using WizardKit;
using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    public class MetaModelUtils
    {
        public static PatternFactory PatternFactory { get; } = new PatternFactory(includeStandardPatterns: true);

        public static IServiceProvider ServiceProvider { get; private set; }

        /// <summary>Visual Studio's own, as <see cref="MetaModelService"/>: see <see cref="FindMetadataServices"/>.</summary>
        public static IMetadataProvider MetadataProvider { get; private set; }

        public static IMetaModelService MetaModelService { get; private set; }

        public static AxForm CurrentForm { get; private set; }
        public static AxFormControl CurrentFormControl { get; private set; }
        public static ModelInfo CurrentFormModelInfo { get; private set; }

        /// <summary>The form extension of the designer the add-in was started in, or null.</summary>
        public static AxFormExtension CurrentFormExtension { get; private set; }
        public static ModelInfo CurrentFormExtensionModelInfo { get; private set; }

        /// <summary>
        /// The form control the add-in was started on, with its designer's document, or null when it was started
        /// elsewhere.
        /// </summary>
        public static FormDesignerContext CurrentFormDesigner { get; private set; }

        /// <summary>The table of the designer the add-in was started in, or the one its table extension extends.</summary>
        public static AxTable CurrentTable { get; private set; }
        public static ModelInfo CurrentTableModelInfo { get; private set; }

        /// <summary>The table extension of the designer the add-in was started in, or null.</summary>
        public static AxTableExtension CurrentTableExtension { get; private set; }
        public static ModelInfo CurrentTableExtensionModelInfo { get; private set; }

        /// <summary>
        /// The table node the add-in was started on, with its designer's document, or null when it was started
        /// elsewhere.
        /// </summary>
        public static TableDesignerContext CurrentTableDesigner { get; private set; }

        /// <summary>
        /// Where a wizard can add a field for the EDT it creates: the table node the add-in was started on. Null when
        /// it was started elsewhere.
        /// </summary>
        public static ITableFieldTarget CurrentTableFieldTarget => CurrentTableDesigner;

        /// <summary>The menu of the designer the add-in was started in, or the one its menu extension extends.</summary>
        public static AxMenu CurrentMenu { get; private set; }
        /// <summary>The submenu clicked, or the one holding the element clicked; null at the menu's root.</summary>
        public static AxMenuElementSubMenu CurrentMenuElementSubMenu { get; private set; }
        public static AxMenuElementMenuItem CurrentMenuElementMenuItem { get; private set; }
        public static ModelInfo CurrentMenuModelInfo { get; private set; }

        /// <summary>The menu extension of the designer the add-in was started in, or null.</summary>
        public static AxMenuExtension CurrentMenuExtension { get; private set; }
        public static ModelInfo CurrentMenuExtensionModelInfo { get; private set; }

        /// <summary>
        /// The menu node the add-in was started on, with its designer's document, or null when it was started
        /// elsewhere.
        /// </summary>
        public static MenuDesignerContext CurrentMenuDesigner { get; private set; }

        /// <summary>
        /// Where a wizard can refer to the menu item it creates: the form control or the menu node the add-in was
        /// started on. Null when it was started elsewhere.
        /// </summary>
        public static IMenuItemTarget CurrentMenuItemTarget => (IMenuItemTarget)CurrentFormDesigner ?? CurrentMenuDesigner;

        /// <summary>
        /// The base enum the add-in was started on, from the enum or one of its extensions, at any node; null elsewhere.
        /// </summary>
        public static string CurrentEnumName { get; private set; }

        public static List<D365Project> Projects { get; private set; } = new List<D365Project>();

        /// <summary>
        /// Position in <see cref="Projects"/> of the project to propose by default: the one the add-in was started on
        /// from Solution Explorer, else the solution's startup project, else the first one.
        /// </summary>
        public static int PreferredProjectIndex
        {
            get
            {
                var selection = SolutionExplorerSelection.Current;
                int index = selection == null ? -1 : Projects.FindIndex(x => x.VSProjectNode == selection.Project);
                if (index < 0) index = StartupProjectIndex();
                return index >= 0 ? index : 0;
            }
        }

        /// <summary>
        /// Position in <see cref="Projects"/> of the solution's startup project, or -1: none is set, or it is not one
        /// of them.
        /// </summary>
        private static int StartupProjectIndex()
        {
            var visualStudio = ServiceProvider?.GetService(typeof(EnvDTE.DTE)) as EnvDTE.DTE;
            // Unique names, several with multiple startup projects; null with none.
            var startupNames = visualStudio?.Solution?.SolutionBuild?.StartupProjects as object[];
            if (startupNames == null) return -1;

            return startupNames.OfType<string>()
                .Select(name => Projects.FindIndex(x => string.Equals(x.OAVSProject.UniqueName, name, StringComparison.OrdinalIgnoreCase)))
                .Where(index => index >= 0)
                .DefaultIfEmpty(-1)
                .First();
        }

        /// <summary>The project to propose by default; null when there is none.</summary>
        public static D365Project PreferredProject
        {
            get { return Projects.ElementAtOrDefault(PreferredProjectIndex); }
        }

        /// <summary>
        /// Takes the provider and the service Visual Studio itself uses, each time: they change with its configuration.
        /// An element saved through any other one stays unknown to the cache that the build of a project and the
        /// designers read: "was not found in the metadata", until Visual Studio restarts.
        /// </summary>
        private static void FindMetadataServices()
        {
            if (AxServiceProvider.GetService<IDevelopmentConfigurationService>()?.CurrentConfiguration != null)
            {
                MetadataProvider = DesignMetaModelService.Instance.CurrentMetadataProvider;
                MetaModelService = DesignMetaModelService.Instance.CurrentMetaModelService;
                return;
            }

            // Outside Visual Studio.
            if (MetaModelService != null) return;

            string metadataPath = D365KnowledgeBase.Devbox.PackagesLocalDirectory.Detect();
            if (metadataPath == null) return;

            MetadataProvider = new MetadataProviderFactory().CreateDiskProvider(metadataPath);
            MetaModelService = new MetaModelServiceFactory().Create(MetadataProvider);
        }

        public static void Init()
        {
            if (ServiceProvider == null)
            {
                ServiceProvider = CoreUtility.ServiceProvider ?? new AsyncServiceProvider();
                AxServiceProvider.SetSite(ServiceProvider);
            }

            FindMetadataServices();

            Projects.Clear();

            var projects = CoreUtility.GetAllProjectsInSolution();

            foreach (var project in projects)
            {
                if (project is OAVSProject oavsProject &&
                    oavsProject.Project is VSProjectNode vsProjectNode)
                {
                    var projectModelInfo = vsProjectNode.GetProjectsModelInfo(false);

                    if (projectModelInfo != null &&
                        projectModelInfo.Customization != ModelCustomizationLevel.DoNotAllow &&
                        projectModelInfo.Readonly == false)
                    {
                        var d365Project = new D365Project
                        {
                            OAVSProject = oavsProject,
                            VSProjectNode = vsProjectNode,
                            ModelInfo = new D365ModelInfo
                            {
                                AxModelInfo = projectModelInfo,
                            }
                        };

                        var labelFiles = MetadataProvider.LabelFiles.ListObjectsForModel(projectModelInfo.Name);
                        foreach (var labelFile in labelFiles)
                        {
                            var axLabelFile = MetaModelService.GetLabelFile(labelFile);

                            var d365LabelFile = d365Project.ModelInfo.LabelFiles
                                .FirstOrDefault(x => x.LabelFileId == axLabelFile.LabelFileId);

                            if (d365LabelFile != null)
                            {
                                var labelLanguage = d365LabelFile.Languages
                                    .FirstOrDefault(x => x.Language == axLabelFile.Language);

                                if (labelLanguage == null)
                                {
                                    labelLanguage = new D365LabelLanguage
                                    {
                                        AxLabelFile = axLabelFile,
                                        AxModelInfo = projectModelInfo,
                                    };

                                    if (axLabelFile.Language == "en-US")
                                    {
                                        d365LabelFile.Languages.Insert(0, labelLanguage);
                                    }
                                    else
                                    {
                                        d365LabelFile.Languages.Add(labelLanguage);
                                    }
                                }
                            }
                            else
                            {
                                d365Project.ModelInfo.LabelFiles.Add(new D365LabelFile
                                {
                                    Languages = new List<D365LabelLanguage>
                                    {
                                        new D365LabelLanguage
                                        {
                                            AxLabelFile = axLabelFile,
                                            AxModelInfo = projectModelInfo,
                                        }
                                    }
                                });
                            }
                        }

                        Projects.Add(d365Project);
                    }
                }
            }
        }

        public static void InitFromDesigner(AddinDesignerEventArgs e)
        {
            // Never carried over from the previous click.
            CurrentForm = null;
            CurrentFormControl = null;
            CurrentFormModelInfo = null;

            CurrentTable = null;
            CurrentTableModelInfo = null;
            CurrentTableExtension = null;
            CurrentTableExtensionModelInfo = null;
            CurrentTableDesigner = null;

            CurrentMenu = null;
            CurrentMenuElementSubMenu = null;
            CurrentMenuElementMenuItem = null;
            CurrentMenuModelInfo = null;
            CurrentMenuExtension = null;
            CurrentMenuExtensionModelInfo = null;
            CurrentMenuDesigner = null;

            CurrentFormDesigner = null;
            CurrentFormExtension = null;
            CurrentFormExtensionModelInfo = null;

            CurrentEnumName = null;

            if (e == null)
            {
                Init();
                return;
            }

            if (e.SelectedElement is IForm form)
            {
                InitFromForm(form);
            }
            else if (e.SelectedElement is IFormDesign formDesign)
            {
                InitFromFormDesign(formDesign);
            }
            // The table, the table extension, their Fields node, or one of their fields.
            else if (e.SelectedElement is ITable || e.SelectedElement is ITableExtension || e.SelectedElement is IBaseField ||
                     e.SelectedElement is ITableHasBaseFields || e.SelectedElement is ITableExtensionHasBaseFields)
            {
                InitFromTableNode((IElementDefinition)e.SelectedElement);
            }
            else if (e.SelectedElement is IFormControl formControl)
            {
                InitFromFormControl(formControl);
            }
            else if (e.SelectedElement is IFormControlExtension formControlExtension)
            {
                InitFromFormControlExtension(formControlExtension);
            }
            // The menu, the menu extension, or any of their elements: submenu, menu item, separator...
            else if (e.SelectedElement is Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus.IMenu ||
                     e.SelectedElement is IMenuExtension ||
                     e.SelectedElement is IMenuElement)
            {
                InitFromMenuNode((IElementDefinition)e.SelectedElement);
            }
            else
            {
                Init();
                CurrentEnumName = EnumNameOf(e.SelectedElement);
            }
        }

        /// <summary>The base enum of a node of its designer, or of that of one of its extensions; null for another node.</summary>
        private static string EnumNameOf(object node)
        {
            switch (node)
            {
                case IBaseEnum baseEnum:
                    return baseEnum.Name;
                case IBaseEnumExtension extension:
                    return ExtensionUtils.BaseNameOf(extension.Name);
                case IBaseEnumValue value:
                    return value.BaseEnum?.Name ?? EnumNameOf(value.BaseEnumExtension);
                // The node of the values knows no root: it is known by its designer, the active document.
                case IBaseEnumHasBaseEnumValues _:
                    return DesignerDocuments.ActiveElementName(typeof(AxEnum));
                case IBaseEnumExtensionHasBaseEnumValues _:
                    string extensionName = DesignerDocuments.ActiveElementName(typeof(AxEnumExtension));
                    return extensionName == null ? null : ExtensionUtils.BaseNameOf(extensionName);
                default:
                    return null;
            }
        }

        public static void InitFromForm(IForm form)
        {
            Init();

            CurrentForm = (AxForm)form.GetMetadataType();
            CurrentFormModelInfo = MetaModelService.GetFormModelInfo(CurrentForm.Name).First();
        }

        public static void InitFromTable(ITable table)
        {
            Init();

            CurrentTable = (AxTable)table.GetMetadataType();
            CurrentTableModelInfo = MetaModelService.GetTableModelInfo(CurrentTable.Name).First();
        }

        /// <summary>
        /// The designer's document, a table or a table extension, whichever node was clicked: the root itself, its
        /// Fields node or a field. See <see cref="TableDesignerContext"/>.
        /// </summary>
        /// <remarks>
        /// The Fields node knows no root: its fields do, and an empty one is known by the designer it is in, the
        /// active document. No designer of its kind active: no document, so no <see cref="CurrentTableDesigner"/>.
        /// </remarks>
        public static void InitFromTableNode(IElementDefinition node)
        {
            bool isFieldsNode = node is ITableHasBaseFields || node is ITableExtensionHasBaseFields;

            var root = node as IRootElement ?? node.RootElement ?? (IRootElement)(node as IBaseField)?.Table ??
                (isFieldsNode ? node.VisualChildren.OfType<IBaseField>().FirstOrDefault()?.RootElement : null);
            var fieldsNode = isFieldsNode ? node : TableDesignerContext.FieldsOf(root);

            string rootName;
            bool isExtension;

            if (root != null)
            {
                rootName = root.Name;
                isExtension = root is ITableExtension;

                if (isExtension) InitFromTableExtension((ITableExtension)root);
                else InitFromTable((ITable)root);
            }
            else if (isFieldsNode)
            {
                isExtension = node is ITableExtensionHasBaseFields;
                rootName = DesignerDocuments.ActiveElementName(isExtension ? typeof(AxTableExtension) : typeof(AxTable));
                if (rootName == null) return;

                if (isExtension) InitFromTableExtension(MetaModelService.GetTableExtension(rootName));
                else InitFromTable(rootName);
            }
            else
            {
                return;
            }

            IEnumerable<ModelInfo> rootModels = isExtension
                ? MetaModelService.GetTableExtensionModelInfo(rootName)
                : MetaModelService.GetTableModelInfo(rootName);
            string tableName = isExtension ? ExtensionUtils.BaseNameOf(rootName) : rootName;

            CurrentTableDesigner = new TableDesignerContext(node, fieldsNode, rootName, isExtension, tableName, rootModels);
        }

        /// <summary>A table read from disk: one whose designer gave no automation root.</summary>
        private static void InitFromTable(string tableName)
        {
            Init();

            CurrentTable = MetaModelService.GetTable(tableName);
            CurrentTableModelInfo = MetaModelService.GetTableModelInfo(tableName).FirstOrDefault();
        }

        public static void InitFromTableExtension(ITableExtension tableExtension)
        {
            InitFromTableExtension((AxTableExtension)tableExtension.GetMetadataType());
        }

        /// <summary>The extension, then the table it extends. The extension may be null: not saved yet.</summary>
        private static void InitFromTableExtension(AxTableExtension tableExtension)
        {
            Init();

            CurrentTableExtension = tableExtension;
            if (tableExtension == null) return;

            CurrentTableExtensionModelInfo = MetaModelService.GetTableExtensionModelInfo(tableExtension.Name).FirstOrDefault();

            string tableName = ExtensionUtils.BaseNameOf(tableExtension.Name);
            CurrentTable = MetaModelService.GetTable(tableName);
            CurrentTableModelInfo = MetaModelService.GetTableModelInfo(tableName).FirstOrDefault();
        }

        /// <summary>
        /// The designer's document, a form or a form extension, whichever control was clicked: see
        /// <see cref="FormDesignerContext"/>.
        /// </summary>
        public static void InitFromFormControl(IFormControl formControl)
        {
            var root = formControl.RootElement ?? formControl.FormDesign?.Form;
            IEnumerable<ModelInfo> rootModels;
            string formName;

            if (root is IFormExtension formExtension)
            {
                InitFromFormExtension(formExtension);
                rootModels = MetaModelService.GetFormExtensionModelInfo(CurrentFormExtension.Name);
                formName = FormNameOf(CurrentFormExtension);
            }
            else
            {
                InitFromForm((IForm)root);
                rootModels = MetaModelService.GetFormModelInfo(CurrentForm.Name);
                formName = CurrentForm.Name;
            }

            // Null for a control that a form extension added: it is in no AxForm.
            CurrentFormControl = CurrentForm?.Design.FindControlByName(formControl.Name);
            CurrentFormDesigner = new FormDesignerContext(formControl, root, formName, rootModels);
        }

        /// <summary>
        /// The Design node: the form of its designer, or, in a form-extension designer, the extension and the form it
        /// extends.
        /// </summary>
        public static void InitFromFormDesign(IFormDesign formDesign)
        {
            var root = formDesign.RootElement ?? formDesign.Form;

            if (root is IFormExtension formExtension)
            {
                InitFromFormExtension(formExtension);
            }
            else
            {
                InitFromForm((IForm)root);
            }
        }

        public static void InitFromFormExtension(IFormExtension formExtension)
        {
            Init();

            CurrentFormExtension = (AxFormExtension)formExtension.GetMetadataType();
            CurrentFormExtensionModelInfo = MetaModelService.GetFormExtensionModelInfo(CurrentFormExtension.Name).FirstOrDefault();

            string formName = FormNameOf(CurrentFormExtension);
            CurrentForm = MetaModelService.GetForm(formName);
            CurrentFormModelInfo = MetaModelService.GetFormModelInfo(formName).FirstOrDefault();
        }

        /// <summary>The form an extension extends: an extension is named after it, &lt;Form&gt;.&lt;suffix&gt;.</summary>
        public static string FormNameOf(AxFormExtension formExtension)
        {
            return ExtensionUtils.BaseNameOf(formExtension.Name);
        }

        public static void InitFromFormControlExtension(IFormControlExtension formControlExtension)
        {
            InitFromFormControl(formControlExtension.FormControl);
        }

        /// <summary>
        /// The designer's document, a menu or a menu extension, whichever node was clicked: the root itself or any
        /// element, at any depth. See <see cref="MenuDesignerContext"/>.
        /// </summary>
        public static void InitFromMenuNode(IElementDefinition node)
        {
            var root = node as IRootElement ?? node.RootElement ??
                (IRootElement)(node as IMenuElement)?.Menu;
            IEnumerable<ModelInfo> rootModels;
            string menuName;

            if (root is IMenuExtension menuExtension)
            {
                InitFromMenuExtension(menuExtension);
                rootModels = MetaModelService.GetMenuExtensionModelInfo(CurrentMenuExtension.Name);
                menuName = ExtensionUtils.BaseNameOf(CurrentMenuExtension.Name);
            }
            else
            {
                InitFromMenu((Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus.IMenu)root);
                rootModels = MetaModelService.GetMenuModelInfo(CurrentMenu.Name);
                menuName = CurrentMenu.Name;
            }

            // In the base menu only: none for an element that an extension added.
            AxMenuElementSubMenu holder = null;
            var element = node is IRootElement ? null : FindMenuElement(CurrentMenu?.Elements, (node as INamedElement)?.Name, out holder);

            CurrentMenuElementSubMenu = element as AxMenuElementSubMenu ?? holder;
            CurrentMenuElementMenuItem = element as AxMenuElementMenuItem;
            CurrentMenuDesigner = new MenuDesignerContext(node, root, menuName, rootModels);
        }

        private static void InitFromMenu(Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Menus.IMenu menu)
        {
            Init();

            CurrentMenu = (AxMenu)menu.GetMetadataType();
            CurrentMenuModelInfo = MetaModelService.GetMenuModelInfo(CurrentMenu.Name).First();
        }

        private static void InitFromMenuExtension(IMenuExtension menuExtension)
        {
            Init();

            CurrentMenuExtension = (AxMenuExtension)menuExtension.GetMetadataType();
            CurrentMenuExtensionModelInfo = MetaModelService.GetMenuExtensionModelInfo(CurrentMenuExtension.Name).FirstOrDefault();

            string menuName = ExtensionUtils.BaseNameOf(CurrentMenuExtension.Name);
            CurrentMenu = MetaModelService.GetMenu(menuName);
            CurrentMenuModelInfo = MetaModelService.GetMenuModelInfo(menuName).FirstOrDefault();
        }

        /// <summary>An element of a menu, at any depth, with the submenu holding it (null at the menu's root).</summary>
        private static AxMenuElement FindMenuElement(IEnumerable<AxMenuElement> elements, string name,
                                                     out AxMenuElementSubMenu holder)
        {
            holder = null;
            if (elements == null || name == null) return null;

            foreach (var element in elements)
            {
                if (string.Equals(element.Name, name, StringComparison.OrdinalIgnoreCase)) return element;

                if (element is AxMenuElementSubMenu subMenu)
                {
                    var found = FindMenuElement(subMenu.Elements, name, out holder);
                    if (found != null)
                    {
                        holder = holder ?? subMenu;
                        return found;
                    }
                }
            }
            return null;
        }

        public static void CheckThrowAllowedForm()
        {
            if (CurrentForm == null || CurrentFormModelInfo == null ||
                CurrentFormModelInfo.Customization == ModelCustomizationLevel.DoNotAllow ||
                CurrentFormModelInfo.Readonly)
            {
                throw new Exception("Form not found or customization not allowed");
            }
        }

        public static void CheckThrowAllowedTable()
        {
            if (CurrentTable == null || CurrentTableModelInfo == null ||
                CurrentTableModelInfo.Customization == ModelCustomizationLevel.DoNotAllow ||
                CurrentTableModelInfo.Readonly)
            {
                throw new Exception("Table not found or customization not allowed");
            }
        }

        public static void CheckThrowAllowedMenu()
        {
            if (CurrentMenu == null || CurrentMenuModelInfo == null ||
                CurrentMenuModelInfo.Customization == ModelCustomizationLevel.DoNotAllow ||
                CurrentMenuModelInfo.Readonly)
            {
                throw new Exception("Menu not found or customization not allowed");
            }
        }

        public static void CheckThrowAllowedProjects()
        {
            if (Projects.Count == 0)
            {
                throw new Exception("Projects not found or customization not allowed");
            }
        }

        public static XmlDictionaryReader CreateReader(string xml)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                CloseInput = true,
                // keep this false: you want the CDATA/source content untouched
                IgnoreWhitespace = false,
            };

            var inner = XmlReader.Create(new StringReader(xml), settings);

            return XmlDictionaryReader.CreateDictionaryReader(inner);
        }

        /// <summary>
        /// Keeps the wizard on a page while one of its Type values names nothing that exists, marking the row the
        /// way the page marks a missing value. Runs when the page is left forwards, after the page's own checks.
        /// </summary>
        /// <param name="expected">What the type should have been, to finish the sentence "... is not ".</param>
        public static void CheckTypes<T>(WizardPageChangingEventArgs e, PropertyListPage<T> page,
                                         Func<string, bool> exists, string expected)
            where T : PropertyDefinition, new()
        {
            // Back and Skip leave the page as it is, like the page's own validation.
            if (e.Direction != WizardNavigationDirection.Next && e.Direction != WizardNavigationDirection.Finish) return;

            page.Grid.EndEdit();

            int firstUnknown = -1;
            for (int i = 0; i < page.Properties.Count && i < page.Grid.Rows.Count; i++)
            {
                // An empty type is the page's business: "Type is required."
                string type = page.Properties[i].Type;
                bool known = string.IsNullOrWhiteSpace(type) || exists(type);

                if (known == false && page is DataProviderPage providerPage &&
                    providerPage.CreateTable == true &&
                    string.Equals(type.Trim(), providerPage.TableName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    known = true;
                }

                page.Grid.Rows[i].ErrorText = known ? string.Empty : "Type \"" + type.Trim() + "\" is not " + expected + ".";
                if (!known && firstUnknown < 0) firstUnknown = i;
            }
            if (firstUnknown < 0) return;

            e.Cancel = true;
            page.Grid.Focus();
            page.Grid.CurrentCell = page.Grid.Rows[firstUnknown].Cells[page.TypeColumn.Index];
        }

        public static bool IsDataType(string type)
        {
            return XppBaseTypes.Exists(type) || MetadataSearch.Exists(type, typeof(AxEdt), typeof(AxEnum));
        }

        public static bool IsTable(string type)
        {
            return MetadataSearch.Exists(type, typeof(AxTable));
        }
    }
}
