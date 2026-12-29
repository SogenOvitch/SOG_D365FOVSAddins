using D365KnowledgeBase.Labels;

using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Storage;
using Microsoft.Dynamics.AX.Metadata.Storage.DiskProviders;
using Microsoft.Dynamics.Framework.Tools.Labels;

using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace D365Addins.SharedUtils
{
    public class D365LabelLanguage
    {
        public string LabelFileId => AxLabelFile.LabelFileId;
        public string Language => AxLabelFile.Language;
        public AxLabelFile AxLabelFile { get; set; }
        public ModelInfo AxModelInfo { get; set; }

        public List<D365Label> Labels { get; set; } = new List<D365Label>();

        private LabelEditorController controller;

        public LabelEditorController Controller
        {
            get
            {
                if (controller == null)
                {
                    controller = new LabelControllerFactory()
                        .GetOrCreateLabelController(AxLabelFile, new VSApplicationContext(MetaModelUtils.ServiceProvider));
                }
                return controller;
            }
            set
            {
                controller = value;
            }
        }

        /// <summary>The file with the labels, null when the metadata does not come from the disk.</summary>
        private string ContentFilePath => MetadataStorageUtility
            .FindProvider<IDiskMetadataProvider>(MetaModelUtils.MetadataProvider)?.LabelFiles.GetContentFilePath(AxLabelFile, AxModelInfo);

        /// <summary>The label, read from the file as it is on disk now, or null when it is not there.</summary>
        public LabelEntry Find(string labelId)
        {
            string path = ContentFilePath;
            return path != null && File.Exists(path) ? LabelResourceFile.Read(path).Find(labelId) : null;
        }

        /// <summary>Writes <see cref="Labels"/>, except those the file has. A label stays to be written until its file is saved.</summary>
        public void InsertLabelsIfNotExists(D365Project project = null)
        {
            var pending = Labels.Where(label => label.State == LabelState.Insert).ToList();
            if (pending.Count == 0) return;

            var missing = pending.Where(label => Find(label.LabelId) == null).ToList();
            foreach (var label in missing)
            {
                // The controller has it, and not the file, after a save that failed.
                if (!Controller.Exists(label.LabelId))
                {
                    Controller.Insert(label.LabelId, label.LabelText, label.LabelComment);
                }
            }
            if (missing.Count > 0) Save(missing);

            pending.ForEach(label => label.State = LabelState.Read);
            project?.AddElement(AxLabelFile.Name, AxLabelFile.GetType());
        }

        /// <summary>
        /// Saves the file, and makes sure that it has the labels. The controller empties the file before it writes it,
        /// and does not throw when that fails: the file then gets back what it had.
        /// </summary>
        private void Save(List<D365Label> added)
        {
            string path = ContentFilePath;
            byte[] before = path != null && File.Exists(path) ? File.ReadAllBytes(path) : null;

            Controller.Save();

            if (added.All(label => Find(label.LabelId) != null)) return;
            if (before != null) File.WriteAllBytes(path, before);
            throw new IOException("Label file " + LabelFileId + " (" + Language + ") could not be saved.");
        }
    }
}
