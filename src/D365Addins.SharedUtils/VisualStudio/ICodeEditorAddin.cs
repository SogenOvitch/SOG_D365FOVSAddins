namespace D365Addins.SharedUtils
{
    /// <summary>
    /// An add-in on the right-click menu of the X++ editor. The Finance and Operations tools have no such menu for add-ins:
    /// VSIX adds it, for every class of this assembly that implements this, through <see cref="CodeEditorAddins"/>.
    /// </summary>
    public interface ICodeEditorAddin
    {
        string Caption { get; }

        /// <summary>Whether it is offered in an X++ editor.</summary>
        /// <param name="path"><c>...\AxForm_CustTable.xpp</c>: the type and the name of the element.</param>
        bool CanStartOn(string path);

        void Start();
    }
}
