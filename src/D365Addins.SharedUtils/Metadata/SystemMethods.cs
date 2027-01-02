using D365KnowledgeBase.XppCodeGen;

using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Extensions;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The methods the system has on an element or on a part of a form: <c>insert</c> on a table, <c>active</c> on a data
    /// source, <c>modified</c> on a control... Those the Override menu of a designer lists, without the ones the X++ compiler
    /// then refuses or the system never calls.
    /// </summary>
    public sealed class SystemMethods
    {
        /// <summary>The X++ classes that are not named as the type of the control is.</summary>
        private static readonly Dictionary<Type, string> ControlClasses = new Dictionary<Type, string>
        {
            { typeof(AxFormImageControl), "FormWindowControl" },
            { typeof(AxFormIntegerControl), "FormIntControl" },
            { typeof(AxFormListViewControl), "FormListControl" },
            { typeof(AxFormMenuFunctionButtonControl), "FormFunctionButtonControl" },
            { typeof(AxFormRadioButtonControl), "FormRadioControl" },
        };

        /// <summary>
        /// What the web client does not call on a control, though the metadata does not mark it obsolete: Visual Studio leaves
        /// them out of its menu too.
        /// </summary>
        private static readonly string[] NotCalledOnControl =
        {
            "enter", "gotFocus", "leave", "lostFocus", "mouseDblClick", "mouseDown", "mouseEnter", "mouseMove", "mouseLeave", "mouseUp",
            "textChange", "toolTip",
        };

        /// <summary>In the metadata of a form, but not in its class: the compiler finds nothing to override.</summary>
        private static readonly string[] MissingOnForm = { "attach", "closedCancel", "isListDetailsStyle" };

        private static readonly string[] ClosingModifiers = { "delegate", "final", "static", "private", "internal" };

        /// <summary>The compiler refuses to extend a method with one of these, or warns that the extension is never called.</summary>
        private static readonly string[] ClosingAttributes = { "SysObsolete", "InternalUseOnly" };

        private readonly IReadOnlyList<AxMethod> all;
        private IReadOnlyList<AxMethod> overridable;

        private readonly HashSet<string> excluded;

        private SystemMethods(IEnumerable<AxMethod> methods, params string[] excluded)
        {
            all = methods.GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(x => x.First()).ToList();
            this.excluded = new HashSet<string>(excluded, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>On a table, a view, a map or a data entity.</summary>
        public static SystemMethods OnRecord()
        {
            return new SystemMethods(MetadataSearch.Read<AxTable>("Common")?.Methods ?? Enumerable.Empty<AxMethod>());
        }

        public static SystemMethods OnForm()
        {
            return new SystemMethods(WithInherited("FormRun"), MissingOnForm);
        }

        public static SystemMethods OnDataSource()
        {
            return new SystemMethods(WithInherited("FormDataSource"));
        }

        public static SystemMethods OnDataField()
        {
            return new SystemMethods(WithInherited("FormDataObject"));
        }

        /// <summary>
        /// On a control of its type: <c>AxFormStringControl</c> is <c>FormStringControl</c> in X++. A control written in X++ is
        /// of a class of its own.
        /// </summary>
        public static SystemMethods OnControl(AxFormControl control)
        {
            if (!ControlClasses.TryGetValue(control.GetType(), out string className)) className = control.GetType().Name.Substring("Ax".Length);

            return new SystemMethods(new[] { control.FormControlExtension?.Name, className, "FormControl" }.SelectMany(WithInherited),
                NotCalledOnControl);
        }

        /// <summary>Those that code can override and that the system calls, by name.</summary>
        public IReadOnlyList<AxMethod> Overridable => overridable ?? (overridable = all.Where(IsOverridable)
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToList());

        /// <summary>Whether there is a method of that name, overridable or not.</summary>
        public bool Has(string methodName)
        {
            return all.Any(x => string.Equals(x.Name, methodName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>The header of a method. The system has no code to show: its header is what Visual Studio writes in an override.</summary>
        /// <exception cref="FormatException">The signature cannot be read.</exception>
        public static XppMethodHeader HeaderOf(AxMethod method)
        {
            return XppMethodHeader.Parse(HasCode(method) ? method.Source : method.GetDefaultMethodSource(0));
        }

        /// <summary>A class, then the one it extends, and so on. None when there is no such class.</summary>
        internal static IEnumerable<AxClass> WithBases(string className)
        {
            // A name met twice is a mistake in the code: it would not end.
            var met = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (!string.IsNullOrEmpty(className) && met.Add(className))
            {
                var axClass = MetadataSearch.Read<AxClass>(className);
                if (axClass == null) yield break;

                yield return axClass;

                // Of a class of the system the metadata tells it; of one written in X++ only the code does.
                className = XppClassHeader.TryParse(axClass.Declaration)?.Extends ?? axClass.Extends;
            }
        }

        /// <summary>A method of the system has none: only its name and its parameters are known.</summary>
        internal static bool HasCode(AxMethod method)
        {
            return !string.IsNullOrWhiteSpace(method.Source);
        }

        private static IEnumerable<AxMethod> WithInherited(string className)
        {
            return WithBases(className).SelectMany(x => x.Methods);
        }

        /// <summary>
        /// A method written in X++ has its modifiers and attributes in its code only, one of the system in the metadata only.
        /// </summary>
        private bool IsOverridable(AxMethod method)
        {
            // Those every object has, such as GetHashCode, are not for X++ code. Some, as FormDataSource.next, are keywords.
            if (excluded.Contains(method.Name) || ObjectMethods.Contains(method.Name) || XppNaming.IsKeyword(method.Name) ||
                string.Equals(method.Name, "new", StringComparison.OrdinalIgnoreCase)) return false;

            if (!HasCode(method))
            {
                return !method.IsDelegate && !method.IsFinal && !method.IsStatic && method.Visibility != CompilerVisibility.Private &&
                    !method.Attributes.Any(x => ClosingAttributes.Any(y => x.Name.EndsWith(y + "Attribute", StringComparison.OrdinalIgnoreCase)));
            }

            try
            {
                var header = HeaderOf(method);
                return !ClosingModifiers.Any(header.Has) && ClosingAttributes.All(x => header.Attribute(x) == null);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static readonly Lazy<HashSet<string>> objectMethods = new Lazy<HashSet<string>>(() => new HashSet<string>(
            MetadataSearch.Read<AxClass>("Object")?.Methods.Select(x => x.Name) ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase));

        private static HashSet<string> ObjectMethods => objectMethods.Value;
    }
}
