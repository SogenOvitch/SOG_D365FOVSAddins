using D365KnowledgeBase.Labels;

using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Providers;
using Microsoft.Dynamics.AX.Metadata.Storage;
using Microsoft.Dynamics.AX.Metadata.Storage.DiskProviders;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The search behind a label lookup: the labels of every model, as Dynamics 365 > Find labels searches them.
    /// Hand it to a <see cref="LabelLookupProvider"/>.
    ///
    /// <para>The rules are those of its root, <see cref="LabelSearch"/>: what a text or a label id finds, the three
    /// options, the order and the limit. What is overridden here is where the label files come from: the F&amp;O
    /// metadata provider, which knows every label file of every model with its language, as Find labels does.</para>
    /// </summary>
    public sealed class LabelSearchEngine : LabelSearch, ISearchEngine<LabelSearchQuery, LabelSearchResult>
    {
        private readonly Task<List<LabelSearchFile>> labelFiles;
        private List<string> languages;

        /// <summary>By language. A label file is read once.</summary>
        private readonly Dictionary<string, LabelResolver> resolvers = new Dictionary<string, LabelResolver>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Searches the label files of <see cref="MetaModelUtils.MetadataProvider"/>: call MetaModelUtils.Init first.</summary>
        public LabelSearchEngine()
            : this(MetaModelUtils.MetadataProvider)
        {
        }

        public LabelSearchEngine(IMetadataProvider metadataProvider)
        {
            // Listing the label files means reading the descriptor of each one, a couple of seconds for a full
            // application. Started now, in the background, so that it is done by the time a lookup opens.
            labelFiles = Task.Run(() => LoadLabelFiles(metadataProvider));
        }

        /// <summary>
        /// The languages that have label files, for the lookup's Language list. Read lazily: the first read waits
        /// for the label files to be listed. Empty when they could not be; the search then says why.
        /// </summary>
        public IEnumerable<string> Languages
        {
            get
            {
                foreach (string language in KnownLanguages())
                {
                    yield return language;
                }
            }
        }

        /// <summary>The entry of <see cref="Languages"/> for a language written in any case ("en-us" gives "en-US"); null when there is none.</summary>
        public string FindLanguage(string language)
        {
            return KnownLanguages().FirstOrDefault(known => string.Equals(known, language, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The en-US text of a label reference (@File:Id, @SYS123), or null when there is no such label. The first call
        /// waits for the label files to be listed; a label file is read once.
        /// </summary>
        public string TextOf(string reference)
        {
            return TextOf(reference, LabelLanguages.Base);
        }

        /// <summary>The same in another language.</summary>
        public string TextOf(string reference, string language)
        {
            if (!resolvers.TryGetValue(language, out LabelResolver resolver))
            {
                try
                {
                    resolver = new LabelResolver(language, LabelFiles(language)
                        .Select(file => new KeyValuePair<string, string>(file.LabelFileId, file.Path)));
                    resolvers.Add(language, resolver);
                }
                catch (Exception)
                {
                    // Not kept: SearchAsync fails for the same reason, and its message reaches the lookup.
                    return null;
                }
            }
            return resolver.Resolve(reference);
        }

        public async Task<IReadOnlyList<LabelSearchResult>> SearchAsync(LabelSearchQuery query)
        {
            string text = query?.Text;
            string language = query?.Language;
            LabelSearchMatch match = ToLabelSearchMatch(query?.Match ?? SearchMatch.Text);
            bool showLanguage = string.IsNullOrEmpty(language);

            return await Task.Run(() => Find(text, match, language)
                .Select(hit => new LabelSearchResult(showLanguage ? hit.LabelFileId + " (" + hit.Language + ")" : hit.LabelFileId,
                                                     hit.Reference, hit.Text, hit.Description))
                .ToList()).ConfigureAwait(false);
        }

        /// <summary>The label files the metadata provider listed, of one language or all.</summary>
        protected override IEnumerable<LabelSearchFile> LabelFiles(string language)
        {
            // Never waited for on the UI thread: SearchAsync searches in the background.
            return labelFiles.GetAwaiter().GetResult()
                .Where(file => language == null || string.Equals(file.Language, language, StringComparison.OrdinalIgnoreCase));
        }

        private static LabelSearchMatch ToLabelSearchMatch(SearchMatch match)
        {
            switch (match)
            {
                case SearchMatch.Exact:
                    return LabelSearchMatch.Exact;
                case SearchMatch.Word:
                    return LabelSearchMatch.Word;
                default:
                    return LabelSearchMatch.Anywhere;
            }
        }

        private List<string> KnownLanguages()
        {
            if (languages == null)
            {
                try
                {
                    // A language can be written in several cases ("en-US", "en-Us"): one entry each, in its usual spelling.
                    languages = labelFiles.GetAwaiter().GetResult()
                        .GroupBy(file => file.Language, StringComparer.OrdinalIgnoreCase)
                        .Select(sameLanguage => sameLanguage.GroupBy(file => file.Language).OrderByDescending(spelling => spelling.Count()).First().Key)
                        .OrderBy(language => language, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                }
                catch (Exception)
                {
                    // Not kept: SearchAsync fails for the same reason, and its message reaches the lookup.
                    return new List<string>();
                }
            }
            return languages;
        }

        /// <summary>
        /// Every label file with its language and the path of its text file, the way the tools' own
        /// VSApplicationContext.ReadLabelFiles lists them.
        /// </summary>
        private static List<LabelSearchFile> LoadLabelFiles(IMetadataProvider metadataProvider)
        {
            if (metadataProvider == null)
            {
                throw new InvalidOperationException("No metadata provider: MetaModelUtils.Init() has to run before a label search.");
            }
            IDiskMetadataProvider diskProvider = MetadataStorageUtility.FindProvider<IDiskMetadataProvider>(metadataProvider);
            if (diskProvider == null)
            {
                throw new InvalidOperationException("Labels can only be searched through a disk metadata provider, and "
                                                    + metadataProvider.GetType().Name + " is not built on one.");
            }

            var files = new ConcurrentBag<LabelSearchFile>();
            Parallel.ForEach(diskProvider.LabelFiles.GetPrimaryKeysWithModelInfo(), key =>
            {
                ModelInfo model = key.Item2.FirstOrDefault();
                AxLabelFile labelFile = model == null ? null : diskProvider.LabelFiles.Read(key.Item1, new ModelLoadInfo(model));
                if (labelFile == null)
                {
                    return;
                }

                // The language is the descriptor's, never the name's: some names do not carry it, and the XML leaves
                // it out when it is en-US.
                files.Add(new LabelSearchFile(
                    labelFile.LabelFileId ?? string.Empty,
                    string.IsNullOrEmpty(labelFile.Language) ? "en-US" : labelFile.Language,
                    diskProvider.LabelFiles.GetContentFilePath(labelFile, model)));
            });

            return files.OrderBy(file => file.LabelFileId, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(file => file.Language, StringComparer.OrdinalIgnoreCase)
                        .ToList();
        }
    }
}
