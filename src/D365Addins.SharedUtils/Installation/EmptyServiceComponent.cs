using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public sealed class EmptyServiceComponent : ClassComponent
    {
        private readonly string contractClass;

        public EmptyServiceComponent(D365Project project, string className, string contractClass)
            : base(project, className, "Service class " + className)
        {
            this.contractClass = contractClass;
        }

        protected override AxClass CreateClass()
        {
            return new AxClass()
            {
                Name = className,
                SourceCode = new AxPropertyCollection()
                {
                    Declaration = "public class " + className + " extends SysOperationServiceBase\r\n{\r\n}",
                },
                Methods = new Microsoft.Dynamics.AX.Metadata.Core.Collections.KeyedObjectCollection<AxMethod>
                {
                    new AxMethod()
                    {
                        Name = "process",
                        Source =
                            "    public void process(" + contractClass + " _contract)\r\n" +
                            "    {\r\n" +
                            "        // 1 - Checking missing fields\r\n" +
                            "        //CustParameters parameters = CustParameters::find();\r\n\r\n" +
                            "        //if (!parameters.DefaultCust)\r\n" +
                            "        //{\r\n" +
                            "        //    throw error(strFmt(\"@SYS86936\", tableId2PName(parameters.TableId)));\r\n" +
                            "        //}\r\n\r\n" +
                            "        // 2 - Checking missing record\r\n" +
                            "        //CustTable record;\r\n" +
                            "        //LedgerJournalAC accountNumber = record.AccountNum;\r\n\r\n" +
                            "        //if (!record)\r\n" +
                            "        //{\r\n" +
                            "        //    throw error(strFmt(\"@SYS76877\", strFmt(\"@SYS76498\", tableId2PName(record.TableId), accountNumber)));\r\n" +
                            "        //}\r\n\r\n" +
                            "        // 3 - Success\r\n" +
                            "        //info(\"@SYS80122\");\r\n" +
                            "    }"
                    }
                }
            };
        }
    }
}
