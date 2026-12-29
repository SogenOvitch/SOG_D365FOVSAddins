using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    public sealed class PrivilegeComponent : ElementComponent
    {
        private readonly string menuItemName;
        private readonly EntryPointType menuItemType;
        private readonly AccessGrant grant;
        private readonly string label;

        public PrivilegeComponent(D365Project project, string privilegeName, string menuItemName, EntryPointType menuItemType, AccessGrant grant, string label)
            : base(project, "Security privilege", privilegeName, typeof(AxSecurityPrivilege))
        {
            this.menuItemName = menuItemName;
            this.menuItemType = menuItemType;
            this.grant = grant;
            this.label = label;
        }

        protected override void Write(ModelSaveInfo saveInfo)
        {
            var privilege = new AxSecurityPrivilege()
            {
                Name = Name,
                EntryPoints = new Microsoft.Dynamics.AX.Metadata.Core.Collections.KeyedObjectCollection<AxSecurityEntryPointReference>
                {
                    new AxSecurityEntryPointReference()
                    {
                        Name = menuItemName,
                        ObjectType = menuItemType,
                        ObjectName = menuItemName,
                        Grant = grant,
                    }
                },
                Label = label,
            };

            if (Exists) MetaModelUtils.MetaModelService.UpdateSecurityPrivilege(privilege, saveInfo);
            else MetaModelUtils.MetaModelService.CreateSecurityPrivilege(privilege, saveInfo);
        }
    }
}
