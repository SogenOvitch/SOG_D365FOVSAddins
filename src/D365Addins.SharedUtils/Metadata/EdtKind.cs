namespace D365Addins.SharedUtils
{
    /// <summary>
    /// The kinds of extended data type, as Visual Studio's "New Item" lists them. Each is its own class of the
    /// metadata (AxEdtString, AxEdtEnum...), which is why the kind cannot change once the EDT exists, and why an EDT
    /// can only extend one of its own kind.
    /// </summary>
    public enum EdtKind
    {
        String,
        Integer,
        Int64,
        Real,
        Enum,
        Date,
        Time,
        UtcDateTime,
        Guid,
        Container,
    }
}
