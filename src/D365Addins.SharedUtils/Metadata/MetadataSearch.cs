using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.AX.Metadata.Providers;
using Microsoft.Dynamics.AX.Metadata.Storage;
using Microsoft.Dynamics.Framework.Tools.Core;

using System;
using System.Collections.Generic;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Finds metadata elements the way Application Explorer does: a filter typed as in its search box, over the
    /// element types the caller names. Also tells whether a name exists, to validate what a user typed.
    ///
    /// <para>The elements are those of <see cref="MetaModelUtils.MetadataProvider"/> (call MetaModelUtils.Init first)
    /// plus the kernel ones, which no model holds: Application Explorer lists them under System Objects, and common
    /// types such as NoYes or Common are among them.</para>
    /// </summary>
    public static class MetadataSearch
    {
        // The element types that also exist in the kernel, as Application Explorer lists them.
        private static readonly Dictionary<Type, Func<IEnumerable<string>>> KernelNames = new Dictionary<Type, Func<IEnumerable<string>>>
        {
            { typeof(AxTable), StaticMetaModelService.TableNames },
            { typeof(AxClass), StaticMetaModelService.ClassNames },
            { typeof(AxEnum), StaticMetaModelService.EnumerationNames },
            { typeof(AxEdt), StaticMetaModelService.ExtendedDataTypeNames },
            { typeof(AxView), StaticMetaModelService.ViewNames },
        };

        /// <summary>
        /// The elements of <paramref name="metadataTypes"/> that pass <paramref name="filter"/>, written as in
        /// Application Explorer: "CustInv", "^Cust.*Jour$", "model:\"Application Suite\" Jour", "type:enum Status".
        /// An empty filter gives every element of those types.
        /// </summary>
        /// <param name="metadataTypes">typeof(AxTable), typeof(AxEdt), typeof(AxEnum)...</param>
        /// <exception cref="FormatException">The filter is not valid.</exception>
        public static IReadOnlyList<MetadataSearchResult> Search(string filter, params Type[] metadataTypes)
        {
            return Search(MetadataFilter.Parse(filter), metadataTypes);
        }

        /// <summary>
        /// The same with a filter already parsed. The closest names come first: the name typed, then the names
        /// starting with it, then the others, each group in alphabetical order.
        /// </summary>
        public static IReadOnlyList<MetadataSearchResult> Search(MetadataFilter filter, params Type[] metadataTypes)
        {
            if (filter == null)
            {
                throw new ArgumentNullException("filter");
            }
            if (metadataTypes == null)
            {
                throw new ArgumentNullException("metadataTypes");
            }

            var found = new List<MetadataSearchResult>();
            foreach (Type metadataType in metadataTypes.Where(filter.MatchesType))
            {
                foreach (Tuple<string, ModelInfoCollection> element in ProviderOf(metadataType).GetPrimaryKeysWithModelInfo())
                {
                    if (filter.MatchesName(element.Item1) && filter.MatchesModels(element.Item2))
                    {
                        found.Add(new MetadataSearchResult(metadataType, element.Item1, element.Item2, false));
                    }
                }

                // A kernel element belongs to no model, so a model filter leaves it out, as in Application Explorer.
                Func<IEnumerable<string>> kernelNames;
                if (!filter.HasModels && KernelNames.TryGetValue(metadataType, out kernelNames))
                {
                    found.AddRange(kernelNames().Where(filter.MatchesName)
                                                .Select(name => new MetadataSearchResult(metadataType, name, new ModelInfoCollection(), true)));
                }
            }

            return found.OrderBy(element => filter.Closeness(element.Name))
                        .ThenBy(element => element.Name, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(element => element.MetadataType.Name, StringComparer.Ordinal)
                        .ToList();
        }

        /// <summary>
        /// True when an element of one of <paramref name="metadataTypes"/> has exactly this name (case ignored).
        /// Any text can be asked about: what cannot be a name is simply not found.
        /// </summary>
        public static bool Exists(string name, params Type[] metadataTypes)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }
            name = name.Trim();
            if (!IsPossibleName(name))
            {
                return false;
            }

            foreach (Type metadataType in metadataTypes)
            {
                Func<IEnumerable<string>> kernelNames;
                if (ProviderOf(metadataType).Exists(name)
                    || (KernelNames.TryGetValue(metadataType, out kernelNames) && kernelNames().Contains(name, StringComparer.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The models that hold the element; none for a kernel element, or a name nothing has.</summary>
        public static IReadOnlyList<ModelInfo> ModelsOf(string name, Type metadataType)
        {
            if (!IsPossibleName(name))
            {
                return new ModelInfo[0];
            }
            ModelInfoCollection models = ProviderOf(metadataType).GetModelInfo(name);
            return models == null ? new ModelInfo[0] : models.ToArray();
        }

        /// <summary>
        /// The element with that name (case ignored), from the models or the kernel, or null when there is none. Any
        /// text can be asked about: what cannot be a name is simply not found.
        /// </summary>
        public static T Read<T>(string name) where T : class, INamedObject
        {
            if (!Exists(name, typeof(T))) return null;

            name = name.Trim();
            bool isKernel = !ProviderOf(typeof(T)).Exists(name);
            return Read(new MetadataSearchResult(typeof(T), name, new ModelInfoCollection(), isKernel)) as T;
        }

        /// <summary>Loads the element behind a result: an AxTable, an AxEdtString, an AxEnum...</summary>
        public static INamedObject Read(MetadataSearchResult element)
        {
            if (element == null)
            {
                throw new ArgumentNullException("element");
            }
            if (!element.IsKernel)
            {
                return ProviderOf(element.MetadataType).Read(element.Name);
            }

            if (element.MetadataType == typeof(AxTable)) return StaticMetaModelService.GetTable(element.Name);
            if (element.MetadataType == typeof(AxClass)) return StaticMetaModelService.GetClass(element.Name);
            if (element.MetadataType == typeof(AxEnum)) return StaticMetaModelService.GetEnum(element.Name);
            if (element.MetadataType == typeof(AxEdt)) return StaticMetaModelService.GetExtendedDataType(element.Name);
            if (element.MetadataType == typeof(AxView)) return StaticMetaModelService.GetView(element.Name);
            return null;
        }

        /// <summary>
        /// False for a text no element can be named. The provider looks a name up as a file: it throws on a character
        /// a file name cannot hold ("List&lt;str&gt;"), and it finds the device names of Windows (con, nul, com1...) in
        /// every model.
        /// </summary>
        private static bool IsPossibleName(string name)
        {
            return MetadataStorageUtility.IsValidArtifactName(name)
                   && !DeviceNames.Contains(name.Split('.')[0].TrimEnd());
        }

        private static readonly HashSet<string> DeviceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        };

        private static IMetadataObjectProvider ProviderOf(Type metadataType)
        {
            IMetadataProvider metadataProvider = MetaModelUtils.MetadataProvider;
            if (metadataProvider == null)
            {
                throw new InvalidOperationException("No metadata provider: MetaModelUtils.Init() has to run before a metadata search.");
            }

            // The provider is the collection of its per-type providers.
            IMetadataObjectProvider provider = metadataProvider.FirstOrDefault(candidate => candidate.MetadataType == metadataType);
            if (provider == null)
            {
                throw new ArgumentException((metadataType == null ? "null" : metadataType.Name) + " is not a type of metadata element.", "metadataTypes");
            }
            return provider;
        }
    }
}
