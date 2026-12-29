using Microsoft.Dynamics.AX.Metadata.Core.MetaModel;
using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    /// <summary>What the menu items of the three kinds have in common: what they open, their label, their access.</summary>
    public abstract class MenuItemComponent<TMenuItem> : ElementComponent
        where TMenuItem : AxMenuItem, new()
    {
        private readonly MenuItemObjectType menuItemObjectType;
        private readonly string menuItemObjectName;
        private readonly string label;

        protected MenuItemComponent(D365Project project, string artifactType, string menuItemName, MenuItemObjectType menuItemObjectType, string menuItemObjectName, string label)
            : base(project, artifactType, menuItemName, typeof(TMenuItem))
        {
            this.menuItemObjectType = menuItemObjectType;
            this.menuItemObjectName = menuItemObjectName;
            this.label = label;
        }

        protected override void Write(ModelSaveInfo saveInfo)
        {
            Save(new TMenuItem
            {
                Name = Name,
                ObjectType = menuItemObjectType,
                Object = menuItemObjectName,
                SubscriberAccessLevel = new AccessGrant()
                {
                    Read = AccessGrantPermission.Allow,
                },
                Label = label,
            }, saveInfo);
        }

        /// <summary>Creates it, or updates it when it exists: the metadata service has its own calls for each kind.</summary>
        protected abstract void Save(TMenuItem menuItem, ModelSaveInfo saveInfo);
    }
}
