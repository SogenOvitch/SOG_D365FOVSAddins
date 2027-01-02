using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.Core.Collections;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>The data sources, the fields and the controls of a form, by the names <see cref="ExtensionTarget.OfPart"/> takes.</summary>
    public static class FormParts
    {
        /// <summary>The parts of a kind, in the order of the form, each with what it is: its table, or the type of the control.</summary>
        public static IEnumerable<ElementSearchResult> Of(AxForm form, XppElementKind kind)
        {
            switch (kind)
            {
                case XppElementKind.FormDataSource:
                    return form.DataSources.Select(x => new ElementSearchResult(x.Name, x.Table));
                case XppElementKind.FormDataField:
                    return DataSources(form).SelectMany(x => x.Fields.Select(y => new ElementSearchResult(x.Name + "." + y.DataField, x.Table)));
                case XppElementKind.FormControl:
                    return Controls(form.Design.Controls).Select(x => new ElementSearchResult(x.Name, TypeOf(x)));
                default:
                    throw new ArgumentException("A " + kind + " is not a part of a form.", nameof(kind));
            }
        }

        /// <summary>
        /// The methods of a part of a form, where more can be added; null when the form has no such part. The name of a field
        /// is that of the metadata.
        /// </summary>
        public static KeyedObjectCollection<AxMethod> MethodsOf(AxForm form, ExtensionTarget part)
        {
            bool Is(string name) => string.Equals(name, part.PartName, StringComparison.OrdinalIgnoreCase);

            switch (part.Kind)
            {
                case XppElementKind.FormDataSource:
                    return form.DataSources.FirstOrDefault(x => Is(x.Name))?.Methods;
                case XppElementKind.FormDataField:
                    return DataSources(form).SelectMany(x => x.Fields.Where(y => Is(x.Name + "." + y.DataField))).FirstOrDefault()?.Methods;
                case XppElementKind.FormControl:
                    return form.Design.FindControlByName(part.PartName)?.Methods;
                default:
                    throw new ArgumentException("A " + part.Kind + " is not a part of a form.", nameof(part));
            }
        }

        /// <summary>The data sources of a form, with those they refer to and derive, at any depth.</summary>
        public static IEnumerable<AxFormDataSource> DataSources(AxForm form)
        {
            return form.DataSources.SelectMany(x => WithInner(x));
        }

        private static IEnumerable<AxFormDataSource> WithInner(AxFormDataSource dataSource)
        {
            var inner = dataSource.ReferencedDataSources.Cast<AxFormDataSource>();
            if (dataSource is AxFormDataSourceRoot root) inner = inner.Concat(root.DerivedDataSources);

            return new[] { dataSource }.Concat(inner.SelectMany(WithInner));
        }

        private static IEnumerable<AxFormControl> Controls(IEnumerable<AxFormControl> controls)
        {
            foreach (var control in controls)
            {
                yield return control;
                if (!(control is AxFormControlWithChildren parent)) continue;
                foreach (var child in Controls(parent.Controls)) yield return child;
            }
        }

        /// <summary>The name Visual Studio gives it: that of its class when it is written in X++.</summary>
        private static string TypeOf(AxFormControl control)
        {
            string extension = control.FormControlExtension?.Name;
            return string.IsNullOrEmpty(extension) ? control.Type.ToString() : extension;
        }
    }
}
