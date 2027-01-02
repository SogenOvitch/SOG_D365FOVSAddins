using D365KnowledgeBase.XppCodeGen;
using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.AX.Metadata.MetaModel;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;

using System;
using System.Linq;

using Classes = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Classes;
using DataEntityViews = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.DataEntityViews;
using Maps = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Maps;
using Tables = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;
using Views = Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Views;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The method a designer add-in was started on: what it is on, its signature, and whether a Chain of Command method
    /// can wrap it.
    /// </summary>
    public sealed class DesignerMethod
    {
        private readonly bool overridesSystemMethod;

        private DesignerMethod(DesignerTarget owner, IMethodBase node)
        {
            Owner = owner;

            var method = owner.Methods.FirstOrDefault(x => string.Equals(x.Name, node.Name, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("Method " + node.Name + " has no code yet: save the element, then try again.");
            overridesSystemMethod = owner.IsSystemMethod(method);
            Header = HeaderOf(method);
        }

        /// <summary>What the method is on.</summary>
        public DesignerTarget Owner { get; }

        public ExtensionTarget Target => Owner.Target;

        public XppMethodHeader Header { get; }

        /// <summary>The method of a designer node.</summary>
        /// <exception cref="InvalidOperationException">It is on an element whose methods cannot be extended, or cannot be read. The message is for the user.</exception>
        public static DesignerMethod Of(IMethodBase node)
        {
            if (string.Equals(node.Name, "classDeclaration", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The class declaration is not a method.");

            return new DesignerMethod(OwnerOf(node), node);
        }

        /// <summary>Why no extension class can wrap it, whatever its model, or null.</summary>
        public string Problem()
        {
            return ChainOfCommand.Problem(Header, Target.Kind, overridesSystemMethod, samePackage: true);
        }

        /// <summary>The same for an extension class of a given model: its package has to see the method.</summary>
        public string ProblemIn(ModelInfo model)
        {
            return ChainOfCommand.Problem(Header, Target.Kind, overridesSystemMethod, Owner.IsInPackageOf(model))
                ?? Owner.ProblemIn(model);
        }

        private static DesignerTarget OwnerOf(IMethodBase node)
        {
            var root = node.RootElement;
            switch (node)
            {
                case Classes.IMethod method:
                    return DesignerTarget.OfClass(root ?? method.ClassItem);
                case Tables.IMethod method:
                    return DesignerTarget.Of<AxTable>(root ?? method.Table, XppElementKind.Table);
                case Views.IMethod method:
                    return DesignerTarget.Of<AxView>(root ?? method.View, XppElementKind.View);
                case Maps.IMethod method:
                    return DesignerTarget.Of<AxMap>(root ?? method.Map, XppElementKind.Map);
                case DataEntityViews.IMethod method:
                    return DesignerTarget.Of<AxDataEntityView>(root ?? method.DataEntity, XppElementKind.DataEntity);
                case IFormMethod method:
                    return DesignerTarget.Of<AxForm>(root ?? method.Form, XppElementKind.Form);
                case IFormDataSourceRootMethod method:
                    return DesignerTarget.OfDataSource(method.FormDataSourceRoot, root);
                case IFormDataSourceFieldMethod method:
                    return DesignerTarget.OfDataField(method.FormDataSourceField, root);
                case IFormControlMethod method:
                    return DesignerTarget.OfControl(method.FormControl, root);
                default:
                    throw new InvalidOperationException("The methods of this element cannot be extended with Chain of Command: " +
                        "only those of classes, tables, views, maps, data entities and forms can.");
            }
        }

        private static XppMethodHeader HeaderOf(AxMethod method)
        {
            try
            {
                return XppMethodHeader.Parse(method.Source);
            }
            catch (FormatException ex)
            {
                throw new InvalidOperationException("The signature of method " + method.Name + " could not be read: " + ex.Message, ex);
            }
        }
    }
}
