using D365KnowledgeBase.XppCodeGen;

using Microsoft.Dynamics.AX.Metadata.Collections;
using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// Adds methods to a class, a table, a form... of the project's model, with the variables they need, then adds the
    /// element to the project. A method the element has already is left as it is.
    /// </summary>
    /// <typeparam name="T">The root metadata type: <c>AxClass</c>, <c>AxTable</c>...</typeparam>
    public sealed class MethodComponent<T> : Artifact
        where T : class, INamedObject, ISingleKeyedMetadata<string>, IMethodCollection
    {
        private const string FormDeclaration = "classDeclaration";

        private readonly D365Project project;
        private readonly string elementName;
        private readonly IReadOnlyList<XppMethod> methods;
        private readonly IReadOnlyList<XppField> variables;
        private readonly Func<T> create;

        /// <param name="artifactType">What the methods are, such as "Chain of Command method".</param>
        /// <param name="variables">The variables to declare in the class or the form, unless it has them; null for none.</param>
        /// <param name="create">Makes the element when there is none. Without it, the element has to exist.</param>
        public MethodComponent(D365Project project, string artifactType, string elementName, IReadOnlyList<XppMethod> methods,
                               IReadOnlyList<XppField> variables = null, Func<T> create = null)
            : base(artifactType, elementName + "." + string.Join(", ", methods.Select(x => x.Name)))
        {
            this.project = project;
            this.elementName = elementName;
            this.methods = methods;
            this.variables = variables ?? new XppField[0];
            this.create = create;
            ExistingRule = ExistingArtifactRule.Keep;
        }

        public override bool CheckExists()
        {
            var element = MetadataSearch.Read<T>(elementName);
            return element != null && methods.All(x => Find(element, x.Name) != null);
        }

        public override Task GenerateAsync()
        {
            var existing = MetadataSearch.Read<T>(elementName);
            if (existing == null && create == null) throw new InvalidOperationException(elementName + " was not found.");

            if (existing != null) CheckNotOpenInCodeEditorOnly();

            ExtensionUtils.Change(existing ?? create(), existing == null, project.ModelInfo.AxModelInfo, Add);
            project.AddElement(elementName, typeof(T));

            return Task.CompletedTask;
        }

        private void Add(T element)
        {
            foreach (var variable in variables) Declare(element, variable);

            foreach (var method in methods.Where(x => Find(element, x.Name) == null))
            {
                element.AddMethod(new AxMethod { Name = method.Name, Source = XppWriter.Method(method, 1) });
            }

            if (element is AxClass axClass) XppCompilerMetadata.TryPopulate(axClass, MetaModelUtils.MetadataProvider);
        }

        private void Declare(T element, XppField variable)
        {
            if (element is AxClass axClass)
            {
                axClass.Declaration = XppDeclaration.AddField(axClass.Declaration, variable);
                return;
            }

            // A form has its declaration among its methods. A table, a view... declares no variable.
            var declaration = element is AxForm ? Find(element, FormDeclaration) : null;
            if (declaration == null) throw new InvalidOperationException(elementName + " cannot declare variable " + variable.Name + ".");
            declaration.Source = XppDeclaration.AddField(declaration.Source, variable);
        }

        /// <summary>
        /// An open X++ editor has its designer open too, hidden, and the change goes through it. Should the designer not
        /// be found, writing the file would leave the editor with the old code, for its next save to put back.
        /// </summary>
        private void CheckNotOpenInCodeEditorOnly()
        {
            if (DesignerDocuments.FindCode(elementName, typeof(T)) != null && DesignerFile.Find(elementName, typeof(T)) == null)
            {
                throw new InvalidOperationException(elementName + " is open in the code editor: save it, close it, then generate again.");
            }
        }

        private static AxMethod Find(T element, string name)
        {
            return Enumerable.Range(0, element.MethodCount()).Select(element.GetMethod)
                .FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
