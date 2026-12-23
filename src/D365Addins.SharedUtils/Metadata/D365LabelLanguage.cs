using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.Labels;

using System.Collections.Generic;

namespace D365Addins.SharedUtils
{
    public class D365LabelLanguage
    {
        public string LabelFileId => AxLabelFile.LabelFileId;
        public string Language => AxLabelFile.Language;
        public AxLabelFile AxLabelFile { get; set; }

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

        public void InsertLabelsIfNotExists(D365Project project = null)
        {
            var save = false;
            var addToProject = false;

            foreach (var label in Labels)
            {
                if (label.State == LabelState.Insert)
                {
                    if (!Controller.Exists(label.LabelId))
                    {
                        Controller.Insert(label.LabelId, label.LabelText, label.LabelComment);

                        save = true;
                    }
                    addToProject = true;

                    label.State = LabelState.Read;
                }
            }

            if (save == true)
            {
                Controller.Save();
            }
            if (addToProject == true && project != null)
            {
                project.VSProjectNode.AddModelElementsToProject(new List<MetadataReference>()
                {
                    new MetadataReference(AxLabelFile.Name, AxLabelFile.GetType()),
                });
            }
        }
    }
}
