using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;          // RdlGenerationModes
using Microsoft.Dynamics.AX.Metadata.MetaModel;                 // AxReport
using Microsoft.Dynamics.Framework.Tools.Reports.Build;       // ReportGenerator, ReportGeneratorContext

using System;
using System.IO;
using System.Xml;

using D365KnowledgeBase.Reports;                              // RdlTextbox

namespace D365Addins.SharedUtils
{
    public static class PrecisionDesignText
    {
        private static readonly XmlReaderSettings ReaderSettings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,
            IgnoreProcessingInstructions = true,
            XmlResolver = null
        };

        /// <summary>The design's RDL as Visual Studio hands it to the report designer, and stores it on Ctrl+S when
        /// nothing was changed in the designer.</summary>
        public static string Generate(AxReport report, AxReportDesign design, ModelInfo model)
        {
            var context = new ReportGeneratorContext
            {
                GenerationMode = RdlGenerationModes.Designer,
                MetadataProvider = MetaModelUtils.MetadataProvider,
                ReportModelInfo = model,
            };

            using (var stream = new MemoryStream())
            {
                new ReportGenerator().GenerateRdlForDesign(context, design, report, stream);
                stream.Position = 0;
                return ReadAsImported(stream);
            }
        }

        /// <summary>The design's RDL as a document to edit (with <see cref="RdlTextbox"/>, for instance). Hand it
        /// back to <see cref="Save"/> when done.</summary>
        public static XmlDocument Load(AxReportPrecisionDesign design)
        {
            if (string.IsNullOrWhiteSpace(design.Text))
            {
                throw new InvalidOperationException("The design " + design.Name + " has no text yet: generate it first.");
            }

            try
            {
                return Parse(design.Text);
            }
            catch (XmlException)
            {
                // A text written HTML-escaped (&lt;?xml ...): the F&O readers accept it, so this does too.
                return Parse(design.Text.Replace("&lt;", "<").Replace("&gt;", ">").Trim());
            }
        }

        /// <summary>Puts an edited document back into the design, indented the way the generator writes it, so
        /// that added elements get their line breaks like the rest of the text.</summary>
        public static void Save(AxReportPrecisionDesign design, XmlDocument document)
        {
            // Whitespace kept by the document's own loading would stop the writer from indenting what was added
            // next to it: write from a copy without any.
            XmlDocument copy = Parse(document.OuterXml);

            // The generator's writer settings (PrecisionDesignReportGenerator.GenerateRdl).
            var settings = new XmlWriterSettings { CloseOutput = false, Indent = true, NewLineHandling = NewLineHandling.Entitize };
            using (var stream = new MemoryStream())
            {
                using (XmlWriter writer = XmlWriter.Create(stream, settings))
                {
                    copy.WriteTo(writer);
                }
                stream.Position = 0;
                design.Text = ReadAsImported(stream);
            }
        }

        /// <summary>What PrecisionDesignImporter does with the file the designer saved.</summary>
        private static string ReadAsImported(Stream stream)
        {
            var xml = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            using (XmlReader reader = XmlReader.Create(stream, ReaderSettings))
            {
                xml.Load(reader);
            }
            return xml.InnerXml;
        }

        private static XmlDocument Parse(string text)
        {
            var xml = new XmlDocument { PreserveWhitespace = false, XmlResolver = null };
            using (XmlReader reader = XmlReader.Create(new StringReader(text), ReaderSettings))
            {
                xml.Load(reader);
            }
            return xml;
        }
    }
}
