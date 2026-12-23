using System;
using System.IO;
using System.Runtime.InteropServices;

namespace D365Addins.SharedUtils
{
    /// <summary>The designer windows open in Visual Studio, found by the element they show.</summary>
    public static class DesignerDocuments
    {
        /// <summary>
        /// The open document of an element, or null. A designer's document is the element's file:
        /// <c>...\&lt;Model&gt;\AxForm\&lt;Name&gt;.xml</c>, the folder named after the root type.
        /// </summary>
        public static EnvDTE.Document Find(string elementName, Type metadataType)
        {
            var dte = Dte;
            if (dte == null) return null;

            foreach (EnvDTE.Document document in dte.Documents)
            {
                if (string.Equals(Path.GetFileNameWithoutExtension(document.FullName), elementName, StringComparison.OrdinalIgnoreCase) &&
                    IsOf(document, metadataType))
                {
                    return document;
                }
            }
            return null;
        }

        /// <summary>
        /// The open X++ editor of an element, or null. Its file is <c>...\XppSource\&lt;Model&gt;\AxForm_&lt;Name&gt;.xpp</c>,
        /// named after the root type and the element.
        /// </summary>
        public static EnvDTE.Document FindCode(string elementName, Type metadataType)
        {
            var dte = Dte;
            if (dte == null) return null;

            string fileName = metadataType.Name + "_" + elementName + ".xpp";
            foreach (EnvDTE.Document document in dte.Documents)
            {
                if (string.Equals(Path.GetFileName(document.FullName), fileName, StringComparison.OrdinalIgnoreCase))
                {
                    return document;
                }
            }
            return null;
        }

        /// <summary>
        /// The element of the active document when it is of <paramref name="metadataType"/>, or null. When a designer
        /// add-in is started, the designer it was started from: the right-click activates it.
        /// </summary>
        public static string ActiveElementName(Type metadataType)
        {
            EnvDTE.Document document;
            try
            {
                document = Dte?.ActiveDocument;
            }
            catch (Exception ex) when (ex is COMException || ex is ArgumentException)
            {
                // No document window active.
                return null;
            }

            return document != null && IsOf(document, metadataType)
                ? Path.GetFileNameWithoutExtension(document.FullName)
                : null;
        }

        private static EnvDTE.DTE Dte => MetaModelUtils.ServiceProvider?.GetService(typeof(EnvDTE.DTE)) as EnvDTE.DTE;

        private static bool IsOf(EnvDTE.Document document, Type metadataType)
        {
            return string.Equals(Path.GetFileName(Path.GetDirectoryName(document.FullName)), metadataType.Name,
                                 StringComparison.OrdinalIgnoreCase);
        }
    }
}
