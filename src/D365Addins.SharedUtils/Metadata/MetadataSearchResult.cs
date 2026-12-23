using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;

namespace D365Addins.SharedUtils
{
    /// <summary>One element found by <see cref="MetadataSearch"/>.</summary>
    public sealed class MetadataSearchResult
    {
        internal MetadataSearchResult(Type metadataType, string name, ModelInfoCollection models, bool isKernel)
        {
            MetadataType = metadataType;
            Name = name;
            Models = models;
            IsKernel = isKernel;
        }

        /// <summary>The element type it was found in: typeof(AxTable), typeof(AxEdt)...</summary>
        public Type MetadataType { get; private set; }

        public string Name { get; private set; }

        /// <summary>The models holding it. Empty for a kernel element.</summary>
        public ModelInfoCollection Models { get; private set; }

        /// <summary>True for an element of the kernel (System Objects in Application Explorer).</summary>
        public bool IsKernel { get; private set; }

        public override string ToString()
        {
            return MetadataType.Name + " " + Name;
        }
    }
}
