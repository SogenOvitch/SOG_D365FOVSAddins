using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public sealed class EmptyControllerComponent : ClassComponent
    {
        private readonly string contractClass;
        private readonly string serviceClass;
        private readonly string label;

        public EmptyControllerComponent(D365Project project, string className, string contractClass, string serviceClass, string label)
            : base(project, className, "Controller class " + className)
        {
            this.contractClass = contractClass;
            this.serviceClass = serviceClass;
            this.label = label;
        }

        protected override AxClass CreateClass()
        {
            return new AxClass()
            {
                Name = className,
                SourceCode = new AxPropertyCollection()
                {
                    Declaration = "public class " + className + " extends SysOperationServiceController\r\n{\r\n}",
                },
                Methods = new Microsoft.Dynamics.AX.Metadata.Core.Collections.KeyedObjectCollection<AxMethod>
                {
                    new AxMethod()
                    {
                        Name = "new",
                        Source =
                            "    protected void new(SysOperationExecutionMode _executionMode = SysOperationExecutionMode::Synchronous)\r\n" +
                            "    {\r\n" +
                            "        super(classStr(" + serviceClass + "),\r\n" +
                            "            methodStr(" + serviceClass + ", process),\r\n" +
                            "            _executionMode);\r\n" +
                            "    }\r\n"
                    },
                    new AxMethod()
                    {
                        Name = "defaultCaption",
                        Source =
                            "    public ClassDescription defaultCaption()\r\n" +
                            "    {\r\n" +
                            "        return \"" + label + "\";\r\n" +
                            "    }\r\n"
                    },
                    new AxMethod()
                    {
                        Name = "construct",
                        Source =
                            "    public static " + className + " construct(SysOperationExecutionMode _executionMode = SysOperationExecutionMode::Synchronous)\r\n" +
                            "    {\r\n" +
                            "        " + className + " controller;\r\n\r\n" +
                            "        controller = new " + className + "(_executionMode);\r\n\r\n" +
                            "        return controller;\r\n" +
                            "    }\r\n"
                    },
                    new AxMethod()
                    {
                        Name = "main",
                        Source =
                            "    public static void main(Args _args)\r\n" +
                            "    {\r\n" +
                            "        " + className + " controller;\r\n\r\n" +
                            "        if (_args.parmEnumType() == enumNum(SysOperationExecutionMode))\r\n" +
                            "        {\r\n" +
                            "            controller = " + className + "::construct(_args.parmEnum());\r\n" +
                            "        }\r\n" +
                            "        else\r\n" +
                            "        {\r\n" +
                            "            controller = " + className + "::construct();\r\n" +
                            "        }\r\n" +
                            "        \r\n" +
                            "        //" + contractClass + " contract = controller.getDataContractObject();\r\n" +
                            "        \r\n" +
                            "        // If not set, sets caption to defaultCaption()\r\n" +
                            "        controller.parmDialogCaption();\r\n" +
                            "        controller.parmArgs(_args);\r\n\r\n" +
                            "        controller.startOperation();\r\n" +
                            "    }"
                    },
                }
            };
        }
    }
}
