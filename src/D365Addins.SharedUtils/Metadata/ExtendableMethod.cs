using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Linq;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// A method to extend or to override: one the element has code for, one it inherits, or one of the system that it has no
    /// code for.
    /// </summary>
    public sealed class ExtendableMethod
    {
        private readonly XppElementKind kind;
        private readonly ModelInfo model;
        private readonly bool isSystemMethod;

        /// <param name="kind">What it is on.</param>
        /// <param name="model">The model of its code; null for one of the system.</param>
        /// <param name="isOwn">Whether the element has code for it.</param>
        /// <param name="isSystemMethod">Whether the system has a method of that name on the element.</param>
        /// <param name="origin">Where it comes from, for the user to read.</param>
        internal ExtendableMethod(XppMethodHeader header, XppElementKind kind, ModelInfo model, bool isOwn, bool isSystemMethod, string origin)
        {
            Header = header;
            IsOwn = isOwn;
            Origin = origin;
            this.kind = kind;
            this.model = model;
            this.isSystemMethod = isSystemMethod;
        }

        public string Name => Header.Name;

        public XppMethodHeader Header { get; }

        /// <summary>Whether the element has code for it. It is otherwise one that it can override.</summary>
        public bool IsOwn { get; }

        /// <summary>Where it comes from, such as "System method" or "Inherited from RunBase".</summary>
        public string Origin { get; }

        /// <summary>Its header on one line, for the user to read.</summary>
        public string Signature => (Header.IsVoid ? "void" : Header.ReturnType) + " " + Name +
            "(" + string.Join(", ", Header.Parameters.Select(x => x.Type + " " + x.Name)) + ")";

        /// <summary>Why no extension class of a given model can wrap it, or null.</summary>
        public string ProblemIn(ModelInfo extensionModel)
        {
            return ChainOfCommand.Problem(Header, kind, isSystemMethod, IsIn(extensionModel));
        }

        /// <summary>Why the element, in a given model, cannot override it, or null.</summary>
        public string OverrideProblemIn(ModelInfo ownModel)
        {
            bool isClosed = Header.Has("internal") && !Header.Has("protected") && !IsIn(ownModel);
            return isClosed ? Name + " is internal: only its own package can override it." : null;
        }

        private bool IsIn(ModelInfo other)
        {
            return model != null && string.Equals(model.Module, other.Module, StringComparison.OrdinalIgnoreCase);
        }
    }
}
