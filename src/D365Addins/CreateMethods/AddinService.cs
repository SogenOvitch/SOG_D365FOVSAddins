using D365Addins.SharedUtils;

using D365KnowledgeBase.XppTemplate;

using Microsoft.Dynamics.Framework.Tools.Extensibility;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Classes;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Forms;
using Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables;

namespace D365Addins.CreateMethods
{
    internal static class AddinService
    {
        /// <summary>From a menu that knows no element: proposes the one of the window the user is in.</summary>
        public static void Launch()
        {
            MetaModelUtils.Init();

            foreach (XppElementKind kind in SetupWizard.Kinds)
            {
                string name = DesignerDocuments.ActiveDesignerOrCodeName(MethodOwner.MetadataTypeOf(kind));
                if (name == null) continue;

                Run(kind, name);
                return;
            }
            Run(XppElementKind.Class, string.Empty);
        }

        public static void Launch(AddinDesignerEventArgs designerEventArgs)
        {
            MetaModelUtils.InitFromDesigner(designerEventArgs);

            XppElementKind kind = KindOf(designerEventArgs.SelectedElement);
            // A method, or the node of the methods, may know no element: it is known by its designer, the active window.
            string name = (designerEventArgs.SelectedElement as Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.IRootElement)?.Name
                ?? DesignerDocuments.ActiveDesignerOrCodeName(MethodOwner.MetadataTypeOf(kind));

            Run(kind, name);
        }

        private static void Run(XppElementKind kind, string name)
        {
            new SetupWizard(kind, name).RunDialog(AddinResources.CreateMethods);
        }

        private static XppElementKind KindOf(object node)
        {
            switch (node)
            {
                case ITable _:
                case ITableHasMethods _:
                case Microsoft.Dynamics.Framework.Tools.MetaModel.Automation.Tables.IMethod _:
                    return XppElementKind.Table;
                case IForm _:
                case IFormHasMethods _:
                case IFormMethod _:
                    return XppElementKind.Form;
                default:
                    return XppElementKind.Class;
            }
        }
    }
}
