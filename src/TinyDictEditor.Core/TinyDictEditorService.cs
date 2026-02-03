namespace TinyDictEditor.Core;

public sealed class TinyDictEditorService
{
    private readonly TinyDict _dict;

    public TinyDictEditorService()
    {
        _dict = new TinyDict();
    }

    public TinyDictEditorService(IEnumerable<KeyValuePair<string, IEnumerable<string>>> seed)
    {
        _dict = new TinyDict(seed);
    }

    public IReadOnlyDictionary<string, IReadOnlyList<string>> GetSnapshot()
    {
        return _dict.Snapshot;
    }

    public EditResult AddKey(string key)
    {
        var normalized = NormalizeKey(key);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return EditResult.Fail(ErrorCode.EmptyKey);
        }

        if (_dict.Data.ContainsKey(normalized))
        {
            return EditResult.Fail(ErrorCode.DuplicateKey);
        }

        _dict.Data[normalized] = new List<string>();
        return EditResult.Ok();
    }

    public EditResult RenameKey(string oldKey, string newKey)
    {
        var oldNormalized = NormalizeKey(oldKey);
        var newNormalized = NormalizeKey(newKey);

        if (string.IsNullOrWhiteSpace(oldNormalized))
        {
            return EditResult.Fail(ErrorCode.EmptyKey);
        }

        if (string.IsNullOrWhiteSpace(newNormalized))
        {
            return EditResult.Fail(ErrorCode.EmptyKey);
        }

        if (!_dict.Data.TryGetValue(oldNormalized, out var values))
        {
            return EditResult.Fail(ErrorCode.KeyNotFound);
        }

        if (string.Equals(oldNormalized, newNormalized, StringComparison.Ordinal))
        {
            return EditResult.Fail(ErrorCode.SameName);
        }

        if (_dict.Data.ContainsKey(newNormalized))
        {
            return EditResult.Fail(ErrorCode.DuplicateKey);
        }

        _dict.Data.Remove(oldNormalized);
        _dict.Data[newNormalized] = values;
        return EditResult.Ok();
    }

    public EditResult RemoveKey(string key)
    {
        var normalized = NormalizeKey(key);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return EditResult.Fail(ErrorCode.EmptyKey);
        }

        if (!_dict.Data.Remove(normalized))
        {
            return EditResult.Fail(ErrorCode.KeyNotFound);
        }

        return EditResult.Ok();
    }

    public EditResult AddValue(string key, string value)
    {
        var keyNormalized = NormalizeKey(key);
        var valueNormalized = NormalizeValue(value);

        if (string.IsNullOrWhiteSpace(valueNormalized))
        {
            return EditResult.Fail(ErrorCode.EmptyValue);
        }

        if (!_dict.Data.TryGetValue(keyNormalized, out var values))
        {
            return EditResult.Fail(ErrorCode.KeyNotFound);
        }

        if (values.Contains(valueNormalized))
        {
            return EditResult.Fail(ErrorCode.DuplicateValue);
        }

        values.Add(valueNormalized);
        return EditResult.Ok();
    }

    public EditResult RenameValue(string key, string oldValue, string newValue)
    {
        var keyNormalized = NormalizeKey(key);
        var oldNormalized = NormalizeValue(oldValue);
        var newNormalized = NormalizeValue(newValue);

        if (string.IsNullOrWhiteSpace(newNormalized))
        {
            return EditResult.Fail(ErrorCode.EmptyValue);
        }

        if (!_dict.Data.TryGetValue(keyNormalized, out var values))
        {
            return EditResult.Fail(ErrorCode.KeyNotFound);
        }

        var index = values.IndexOf(oldNormalized);
        if (index < 0)
        {
            return EditResult.Fail(ErrorCode.ValueNotFound);
        }

        if (string.Equals(oldNormalized, newNormalized, StringComparison.Ordinal))
        {
            return EditResult.Fail(ErrorCode.SameName);
        }

        if (values.Contains(newNormalized))
        {
            return EditResult.Fail(ErrorCode.DuplicateValue);
        }

        values[index] = newNormalized;
        return EditResult.Ok();
    }

    public EditResult RemoveValue(string key, string value)
    {
        var keyNormalized = NormalizeKey(key);
        var valueNormalized = NormalizeValue(value);

        if (!_dict.Data.TryGetValue(keyNormalized, out var values))
        {
            return EditResult.Fail(ErrorCode.KeyNotFound);
        }

        if (!values.Remove(valueNormalized))
        {
            return EditResult.Fail(ErrorCode.ValueNotFound);
        }

        return EditResult.Ok();
    }

    private static string NormalizeKey(string? key) => key?.Trim() ?? string.Empty;
    private static string NormalizeValue(string? value) => value?.Trim() ?? string.Empty;
}
