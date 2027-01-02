using Microsoft.Dynamics.AX.Framework.Xlnt.XppParser.Pass2;        // XppCodeParser
using Microsoft.Dynamics.AX.Metadata.Extensions;                   // GetCompleteSource
using Microsoft.Dynamics.AX.Metadata.Extensions.CanonicalForm;     // ModelElementType
using Microsoft.Dynamics.AX.Metadata.MetaModel;                    // AxClass
using Microsoft.Dynamics.AX.Metadata.Providers;                    // IMetadataProvider
using Microsoft.Dynamics.AX.Metadata.XppCompiler;                  // DiagnosticsHandler
using System;
using System.Linq;

namespace D365Addins.SharedUtils
{
    public static class XppCompilerMetadata
    {
        /// <summary>
        /// Fills in what the X++ parser derives from a class's source: its attributes, what it extends, and for each
        /// method its attributes and return type. Call it before <c>CreateClass</c> / <c>UpdateClass</c>.
        /// </summary>
        /// <remarks>
        /// An <see cref="AxClass"/> deserialized from XML carries source text only. The metadata provider stores this
        /// "compiler metadata" in a separate file (the XppMetadata folder) and writes whatever the object holds, so
        /// without this call it stays empty until the model is built. Everything that reads a class through metadata
        /// before that build is then blind: the report designer finds no <c>SRSReportDataSet</c> method and no
        /// contract parameter.
        /// </remarks>
        public static void Populate(AxClass axClass, IMetadataProvider metadataProvider)
        {
            if (!Parse(axClass, metadataProvider, out string problems))
            {
                throw new InvalidOperationException("The generated X++ of " + axClass.Name + " does not parse: " + problems);
            }
        }

        /// <summary>
        /// The same for a class that is not all generated: the user may have left code in it that does not parse, which
        /// is no reason to refuse the change. False when it does not.
        /// </summary>
        public static bool TryPopulate(AxClass axClass, IMetadataProvider metadataProvider)
        {
            return Parse(axClass, metadataProvider, out string _);
        }

        private static bool Parse(AxClass axClass, IMetadataProvider metadataProvider, out string problems)
        {
            using (var diagnostics = new DiagnosticsHandler())
            {
                bool parsed = XppCodeParser.ParseSourceString(
                    axClass.Name, ModelElementType.Class, axClass.GetCompleteSource(), metadataProvider, diagnostics, axClass);

                problems = parsed ? null : string.Join("; ", diagnostics.Diagnostics().Select(item => item.Message));
                return parsed;
            }
        }
    }
}
