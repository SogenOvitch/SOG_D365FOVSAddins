using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// What the user is on, for an add-in that works on methods: an element or a part of a form, and a method of it. Read from
    /// the node of a designer, from Solution Explorer or from the active window, the X++ editor included.
    /// </summary>
    public sealed class MethodSelection
    {
        /// <summary>The metadata types with methods. The methods of an extension are those of what it extends.</summary>
        private static readonly Dictionary<string, XppElementKind> Kinds = new Dictionary<string, XppElementKind>(StringComparer.OrdinalIgnoreCase)
        {
            { nameof(AxClass), XppElementKind.Class },
            { nameof(AxTable), XppElementKind.Table },
            { nameof(AxTableExtension), XppElementKind.Table },
            { nameof(AxView), XppElementKind.View },
            { nameof(AxViewExtension), XppElementKind.View },
            { nameof(AxMap), XppElementKind.Map },
            { nameof(AxDataEntityView), XppElementKind.DataEntity },
            { nameof(AxDataEntityViewExtension), XppElementKind.DataEntity },
            { nameof(AxForm), XppElementKind.Form },
            { nameof(AxFormExtension), XppElementKind.Form },
        };

        private MethodSelection(ExtensionTarget target, string methodName = null)
        {
            Target = target;
            MethodName = methodName;
        }

        public ExtensionTarget Target { get; }

        /// <summary>Null when the user is on none.</summary>
        public string MethodName { get; }

        /// <summary>The node a designer add-in was started on.</summary>
        /// <exception cref="InvalidOperationException">It has no methods that can be extended. The message is for the user.</exception>
        public static MethodSelection OfNode(IElementDefinition node)
        {
            return new MethodSelection(DesignerTarget.Of(node), (node as IMethodBase)?.Name);
        }

        /// <summary>
        /// For an add-in started from a menu that knows no element: the one clicked in Solution Explorer, or else the one of
        /// the active window. Null when there is none with methods.
        /// </summary>
        public static MethodSelection OfWindow()
        {
            var selection = SolutionExplorerSelection.Current;
            if (selection?.ElementType != null) return OfElement(selection.ElementType.Name, selection.ElementName);

            string path = DesignerDocuments.ActiveDocument?.FullName;
            if (string.IsNullOrEmpty(path)) return null;

            return IsCodeFile(path)
                ? OfCode(path, CodeEditorText.Active())
                : OfElement(Path.GetFileName(Path.GetDirectoryName(path)), Path.GetFileNameWithoutExtension(path));
        }

        /// <summary>Whether the file of an X++ editor is the code of an element with methods that can be extended.</summary>
        public static bool IsCodeOfElement(string path)
        {
            return IsCodeFile(path) && OfElement(path) != null;
        }

        /// <summary>
        /// What a caret is in: the code of a form has that of its data sources, of their fields and of its controls in it.
        /// </summary>
        /// <param name="path"><c>...\AxForm_CustTable.xpp</c>: the type and the name of the element.</param>
        /// <param name="code">Null when it cannot be read: the element alone is then given.</param>
        internal static MethodSelection OfCode(string path, CodeEditorText code)
        {
            var element = OfElement(path);
            if (element == null || code == null) return element;

            var position = XppCodePosition.Of(code.Text, code.Caret);
            // A method with the name of a keyword is written with @ in front.
            return new MethodSelection(PartOf(element.Target, position.Classes) ?? element.Target, position.MethodName?.TrimStart('@'));
        }

        private static ExtensionTarget PartOf(ExtensionTarget form, IReadOnlyList<XppClassHeader> classes)
        {
            var part = classes.LastOrDefault();
            if (form.Kind != XppElementKind.Form || part == null) return null;

            if (part.Attribute("Control") != null) return ExtensionTarget.OfControl(form.RootName, part.Name);
            if (part.Attribute("DataSource") != null) return ExtensionTarget.OfDataSource(form.RootName, part.Name);

            var dataSource = classes.LastOrDefault(x => x.Attribute("DataSource") != null);
            return part.Attribute("DataField") != null && dataSource != null
                ? ExtensionTarget.OfDataField(form.RootName, dataSource.Name, part.Name)
                : null;
        }

        /// <summary>The element of an X++ file: its name is the type, an underscore, and the name of the element.</summary>
        private static MethodSelection OfElement(string codePath)
        {
            string[] parts = Path.GetFileNameWithoutExtension(codePath).Split(new[] { '_' }, 2);
            return parts.Length < 2 ? null : OfElement(parts[0], parts[1]);
        }

        private static MethodSelection OfElement(string metadataType, string name)
        {
            return Kinds.TryGetValue(metadataType, out XppElementKind kind)
                ? new MethodSelection(ExtensionTarget.Of(kind, ExtensionUtils.BaseNameOf(name)))
                : null;
        }

        private static bool IsCodeFile(string path)
        {
            return string.Equals(Path.GetExtension(path), ".xpp", StringComparison.OrdinalIgnoreCase);
        }
    }
}
