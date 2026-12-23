using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public sealed class EmptyDataContractComponent : ClassComponent
    {
        public EmptyDataContractComponent(D365Project project, string className)
            : base(project, className, "DataContract class " + className)
        {
        }

        protected override AxClass CreateClass()
        {
            return new AxClass()
            {
                Name = className,
                SourceCode = new AxPropertyCollection()
                {
                    Declaration =
                        "[DataContract]\r\n" +
                        "//[SysOperationAlwaysInitialize]\r\n" +
                        "public class " + className + " //implements SysOperationInitializable, SysOperationValidatable\r\n" +
                        "{\r\n" +
                        "    //private RecId recId;\r\n\r\n" +
                        "    //[DataMember, SysOperationControlVisibility(true)]\r\n" +
                        "    //public RecId parmRecId(RecId _recId = recId)\r\n" +
                        "    //{\r\n" +
                        "    //    recId = _recId;\r\n" +
                        "    //    return recId;\r\n" +
                        "    //}\r\n\r\n" +
                        "    //public void initialize()\r\n" +
                        "    //{\r\n" +
                        "    //}\r\n\r\n" +
                        "    //public boolean validate()\r\n" +
                        "    //{\r\n" +
                        "    //    boolean isValid = true;\r\n\r\n" +
                        "    //    if (!recId)\r\n" +
                        "    //    {\r\n" +
                        "    //        error(strFmt(\"@SYS84378\", extendedTypeId2pname(extendedTypeNum(RecId))));\r\n" +
                        "    //        isValid = false;\r\n" +
                        "    //    }\r\n\r\n" +
                        "    //    return isValid;\r\n" +
                        "    //}\r\n" +
                        "}",
                },
            };
        }
    }
}
