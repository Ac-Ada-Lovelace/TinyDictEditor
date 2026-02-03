namespace TinyDictEditor.Core;

public enum ErrorCode
{
    None,
    EmptyKey,
    DuplicateKey,
    KeyNotFound,
    EmptyValue,
    DuplicateValue,
    ValueNotFound,
    SameName
}

public readonly record struct EditResult(bool Success, ErrorCode Error)
{
    public static EditResult Ok() => new(true, ErrorCode.None);
    public static EditResult Fail(ErrorCode error) => new(false, error);
}
