using WizardKit.Templates;

namespace D365Addins.SharedUtils
{
    /// <summary>Where a wizard can add a field for the extended data type it creates: a table, or a table extension.</summary>
    public interface ITableFieldTarget : IDesignerTarget
    {
        /// <summary>
        /// The step that adds the field, to run after the one creating the EDT. The field's type comes from the EDT
        /// as it is then, which may be one that already existed.
        /// </summary>
        InstallationComponent CreateComponent(D365Project project, string edtName);
    }
}
