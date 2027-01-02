using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The methods the system has on the parts of a form, which code on the part overrides: <c>active</c> on a data
    /// source, <c>modified</c> on a control... Another method there belongs to that form alone.
    /// </summary>
    public static class FormSystemMethods
    {
        /// <summary>The X++ classes that are not named as the type of the control is.</summary>
        private static readonly Dictionary<string, string> ControlClasses = new Dictionary<string, string>
        {
            { "FormIntegerControl", "FormIntControl" },
            { "FormListViewControl", "FormListControl" },
            { "FormMenuFunctionButtonControl", "FormFunctionButtonControl" },
            { "FormRadioButtonControl", "FormRadioControl" },
        };

        public static bool IsOverrideOnDataSource(AxMethod method)
        {
            return CallsSuper(method) || Has("FormDataSource", method.Name);
        }

        public static bool IsOverrideOnDataField(AxMethod method)
        {
            return CallsSuper(method) || Has("FormDataObject", method.Name);
        }

        /// <summary>On a control of its type: <c>AxFormStringControl</c> is <c>FormStringControl</c> in X++.</summary>
        public static bool IsOverrideOnControl(AxFormControl control, AxMethod method)
        {
            string className = control.GetType().Name.Substring("Ax".Length);
            if (ControlClasses.TryGetValue(className, out string other)) className = other;

            return CallsSuper(method) || Has(className, method.Name) || Has("FormControl", method.Name);
        }

        /// <summary>Only an override can. The system tells nothing of some methods, as those of the controls written in X++.</summary>
        private static bool CallsSuper(AxMethod method)
        {
            return Regex.IsMatch(method.Source, @"\bsuper\s*\(", RegexOptions.IgnoreCase);
        }

        /// <summary>Whether a class of the system has the method, or one it extends.</summary>
        private static bool Has(string className, string methodName)
        {
            for (var axClass = MetadataSearch.Read<AxClass>(className); axClass != null;
                 axClass = string.IsNullOrEmpty(axClass.Extends) ? null : MetadataSearch.Read<AxClass>(axClass.Extends))
            {
                if (axClass.Methods.Any(x => string.Equals(x.Name, methodName, StringComparison.OrdinalIgnoreCase))) return true;
            }
            return false;
        }
    }
}
