using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Core;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell.Interop;

// Core has one too.
using IRootElement = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.IRootElement;

using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The file of an element open in a designer, changed on disk rather than through the designer: what the designer
    /// has unsaved is saved first, the change is written without the "modified outside" prompt, then the designer
    /// reloads the file and shows it.
    /// </summary>
    /// <remarks>
    /// Read and written with the designer's own calls (<see cref="DesignMetaModelService.LoadMetadataRootElement(string)"/>,
    /// <see cref="DesignMetaModelService.SaveMetadataRootElement"/>), so what is read is what the reload shows.
    /// The reload empties the designer's undo history.
    /// </remarks>
    public sealed class DesignerFile
    {
        // __VSRDTATTRIB.RDTA_DocDataReloaded: what Visual Studio tells the document table after its own reload.
        private const uint DocDataReloaded = 0x00010000;

        private DesignerFile(EnvDTE.Document document, Type metadataType, string elementName)
        {
            Document = document;
            MetadataType = metadataType;
            ElementName = elementName;
        }

        public EnvDTE.Document Document { get; }

        public Type MetadataType { get; }

        public string ElementName { get; }

        /// <summary>The element's XML file, as the designer has it open.</summary>
        public string FilePath => Document.FullName;

        /// <summary>The designer of the element, which must be open.</summary>
        public static DesignerFile Of(string elementName, Type metadataType)
        {
            return Find(elementName, metadataType)
                ?? throw new InvalidOperationException("The designer of " + elementName + " was not found among the open windows.");
        }

        /// <summary>The designer of the element when it is open, else null.</summary>
        public static DesignerFile Find(string elementName, Type metadataType)
        {
            var document = DesignerDocuments.Find(elementName, metadataType);
            return document == null ? null : new DesignerFile(document, metadataType, elementName);
        }

        /// <summary>
        /// The element as its designer has it, unsaved changes included, when it is open; else as on disk. Null when
        /// there is none.
        /// </summary>
        public static T ReadAsOpen<T>(string elementName) where T : class, INamedObject
        {
            var root = Find(elementName, typeof(T))?.Root as IRootElement;
            return root?.GetMetadataType() as T ?? MetadataSearch.Read<T>(elementName);
        }

        /// <summary>
        /// Saves the designer when it, or its X++ editor, has unsaved changes. The designer's save takes the open X++
        /// editor's text into the file and marks the editor saved.
        /// </summary>
        /// <remarks>
        /// Saving the X++ editor itself would save the designer too, but from a document-saved handler that may run
        /// after the file is read here. Marking the designer unsaved first is what that handler does before its
        /// <c>SaveFromXpp</c>.
        /// </remarks>
        public void SaveUnsaved()
        {
            var code = DesignerDocuments.FindCode(ElementName, MetadataType);
            if (code != null && !code.Saved)
            {
                Document.Saved = false;
            }
            if (!Document.Saved)
            {
                Document.Save();
            }
        }

        /// <summary>The element as on disk, read as the designer reads it.</summary>
        public ISingleKeyedMetadata<string> Read()
        {
            return DesignMetaModelService.Instance.LoadMetadataRootElement(FilePath);
        }

        /// <summary>
        /// Writes the element to its file, in the file's model, while the file change is ignored: the designer would
        /// otherwise ask whether to reload it. Then reloads the designer.
        /// </summary>
        public void WriteAndReload(ISingleKeyedMetadata<string> element)
        {
            var fileChange = MetaModelUtils.ServiceProvider.GetService(typeof(SVsFileChangeEx)) as IVsFileChangeEx;

            fileChange?.IgnoreFile(0, FilePath, 1);
            try
            {
                DesignMetaModelService.Instance.SaveMetadataRootElement(element, FilePath);
            }
            finally
            {
                if (fileChange != null)
                {
                    // Delivers the pending notification while it is still ignored.
                    fileChange.SyncFile(FilePath);
                    fileChange.IgnoreFile(0, FilePath, 0);
                }
            }

            Reload();
        }

        /// <summary>
        /// The designer's root node (an <c>IForm</c>, an <c>IFormExtension</c>...), after the reload the new one; null
        /// if the window shows none.
        /// </summary>
        public IElementDefinition Root
        {
            get
            {
                return Document.Windows.Cast<EnvDTE.Window>()
                    .Select(x => x.Object as IElementDefinition)
                    .FirstOrDefault(x => x != null);
            }
        }

        /// <summary>Reloads the designer from the file, as its Yes to "modified outside, reload?" does.</summary>
        private void Reload()
        {
            var table = MetaModelUtils.ServiceProvider.GetService(typeof(SVsRunningDocumentTable)) as IVsRunningDocumentTable
                ?? throw new InvalidOperationException("The running document table is not available: reopen " + ElementName + " to see the change.");

            IntPtr docDataPointer;
            ErrorHandler.ThrowOnFailure(table.FindAndLockDocument((uint)_VSRDTFLAGS.RDT_NoLock, FilePath,
                out IVsHierarchy _, out uint _, out docDataPointer, out uint cookie));

            if (docDataPointer == IntPtr.Zero)
            {
                throw new InvalidOperationException(ElementName + " is not open: nothing to reload.");
            }

            try
            {
                var docData = Marshal.GetObjectForIUnknown(docDataPointer) as IVsPersistDocData
                    ?? throw new InvalidOperationException("The designer of " + ElementName + " cannot be reloaded: reopen it to see the change.");

                ErrorHandler.ThrowOnFailure(docData.ReloadDocData(0));
                table.NotifyDocumentChanged(cookie, DocDataReloaded);
            }
            finally
            {
                Marshal.Release(docDataPointer);
            }
        }
    }
}
