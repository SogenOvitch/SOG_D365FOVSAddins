using Microsoft.Dynamics.AX.Metadata.MetaModel;

namespace D365Addins.SharedUtils
{
    /// <summary>
    /// A designer node a wizard can put a reference to what it creates in: a form control, a menu, a table... What the
    /// wizard shows about it; what it creates there is up to the kind of target (<see cref="IMenuItemTarget"/>,
    /// <see cref="ITableFieldTarget"/>).
    /// </summary>
    public interface IDesignerTarget
    {
        /// <summary>The wizard's caption for the option, such as "Add button ?".</summary>
        string Caption { get; }

        /// <summary>Where the reference goes, for a user to read.</summary>
        string DisplayText { get; }

        /// <summary>
        /// Why the reference cannot go there for a project in <paramref name="model"/>, or null when it can. Only what
        /// holds while the wizard is open: what the user can change meanwhile, such as the designer's contents, is
        /// checked when installing.
        /// </summary>
        string CannotAddReason(ModelInfo model);
    }
}
