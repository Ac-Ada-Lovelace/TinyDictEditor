using System.Collections.ObjectModel;
using TinyDictEditor.Core;
using TinyDictEditor.Mvvm;

namespace TinyDictEditor.Presentation;

public sealed class MainViewModel : ObservableObject
{
    private static readonly ObservableCollection<ValueItemViewModel> EmptyValues = new();

    private readonly TinyDictEditorService _service;

    private KeyItemViewModel? _selectedKey;
    private ObservableCollection<ValueItemViewModel> _selectedValues;
    private ValueItemViewModel? _selectedValue;
    private string _keyInputText = string.Empty;
    private string _valueInputText = string.Empty;
    private string _statusMessage = "Ready";
    private bool _isError;

    public MainViewModel(TinyDictEditorService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _selectedValues = EmptyValues;

        Keys = new ObservableCollection<KeyItemViewModel>();
        LoadFromSnapshot(service.GetSnapshot());

        AddKeyCommand = new RelayCommand(AddKey, CanAddKey);
        RenameKeyCommand = new RelayCommand(RenameKey, CanRenameKey);
        RemoveKeyCommand = new RelayCommand(RemoveKey, CanRemoveKey);
        AddValueCommand = new RelayCommand(AddValue, CanAddValue);
        RenameValueCommand = new RelayCommand(RenameValue, CanRenameValue);
        RemoveValueCommand = new RelayCommand(RemoveValue, CanRemoveValue);

        if (Keys.Count > 0)
        {
            SelectedKey = Keys[0];
        }
    }

    public static MainViewModel CreateWithSampleData()
    {
        var seed = new Dictionary<string, IEnumerable<string>>(StringComparer.Ordinal)
        {
            { "Colors", new[] { "Red", "Green", "Blue" } },
            { "Fruits", new[] { "Apple", "Banana", "Cherry" } }
        };

        var service = new TinyDictEditorService(seed);
        return new MainViewModel(service);
    }

    public ObservableCollection<KeyItemViewModel> Keys { get; }

    public KeyItemViewModel? SelectedKey
    {
        get => _selectedKey;
        set
        {
            if (!SetProperty(ref _selectedKey, value))
            {
                return;
            }

            SelectedValues = _selectedKey?.Values ?? EmptyValues;
            SelectedValue = SelectedValues.FirstOrDefault();
            RaisePropertyChanged(nameof(HasSelectedKey));
            RaisePropertyChanged(nameof(IsNoKeySelected));
            RefreshCommands();
        }
    }

    public ObservableCollection<ValueItemViewModel> SelectedValues
    {
        get => _selectedValues;
        private set => SetProperty(ref _selectedValues, value);
    }

    public ValueItemViewModel? SelectedValue
    {
        get => _selectedValue;
        set
        {
            if (!SetProperty(ref _selectedValue, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(HasSelectedValue));
            RefreshCommands();
        }
    }

    public string KeyInputText
    {
        get => _keyInputText;
        set
        {
            if (SetProperty(ref _keyInputText, value))
            {
                RefreshCommands();
            }
        }
    }

    public string ValueInputText
    {
        get => _valueInputText;
        set
        {
            if (SetProperty(ref _valueInputText, value))
            {
                RefreshCommands();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public bool IsError
    {
        get => _isError;
        set => SetProperty(ref _isError, value);
    }

    public bool HasSelectedKey => SelectedKey != null;
    public bool HasSelectedValue => SelectedValue != null;
    public bool IsNoKeySelected => SelectedKey == null;

    public RelayCommand AddKeyCommand { get; }
    public RelayCommand RenameKeyCommand { get; }
    public RelayCommand RemoveKeyCommand { get; }
    public RelayCommand AddValueCommand { get; }
    public RelayCommand RenameValueCommand { get; }
    public RelayCommand RemoveValueCommand { get; }

    private void LoadFromSnapshot(IReadOnlyDictionary<string, IReadOnlyList<string>> snapshot)
    {
        foreach (var pair in snapshot)
        {
            Keys.Add(new KeyItemViewModel(pair.Key, pair.Value));
        }
    }

    private void AddKey()
    {
        var normalized = NormalizeInput(KeyInputText);
        var result = _service.AddKey(normalized);
        if (!result.Success)
        {
            SetStatusFromError(result.Error);
            return;
        }

        var keyVm = new KeyItemViewModel(normalized, Array.Empty<string>());
        Keys.Add(keyVm);
        SelectedKey = keyVm;
        KeyInputText = string.Empty;
        SetStatus("Key added.", false);
    }

    private void RenameKey()
    {
        if (SelectedKey == null)
        {
            return;
        }

        var normalized = NormalizeInput(KeyInputText);
        var oldName = SelectedKey.DisplayName;
        var result = _service.RenameKey(oldName, normalized);
        if (!result.Success)
        {
            SetStatusFromError(result.Error);
            return;
        }

        SelectedKey.DisplayName = normalized;
        KeyInputText = string.Empty;
        SetStatus("Key renamed.", false);
        RefreshCommands();
    }

    private void RemoveKey()
    {
        if (SelectedKey == null)
        {
            return;
        }

        var keyToRemove = SelectedKey;
        var index = Keys.IndexOf(keyToRemove);
        var result = _service.RemoveKey(keyToRemove.DisplayName);
        if (!result.Success)
        {
            SetStatusFromError(result.Error);
            return;
        }

        Keys.Remove(keyToRemove);
        SelectedKey = Keys.Count > 0 ? Keys[Math.Min(index, Keys.Count - 1)] : null;
        SetStatus("Key removed.", false);
    }

    private void AddValue()
    {
        if (SelectedKey == null)
        {
            return;
        }

        var normalized = NormalizeInput(ValueInputText);
        var result = _service.AddValue(SelectedKey.DisplayName, normalized);
        if (!result.Success)
        {
            SetStatusFromError(result.Error);
            return;
        }

        var valueVm = new ValueItemViewModel(normalized);
        SelectedKey.Values.Add(valueVm);
        SelectedValue = valueVm;
        ValueInputText = string.Empty;
        SetStatus("Value added.", false);
    }

    private void RenameValue()
    {
        if (SelectedKey == null || SelectedValue == null)
        {
            return;
        }

        var normalized = NormalizeInput(ValueInputText);
        var oldValue = SelectedValue.Text;
        var result = _service.RenameValue(SelectedKey.DisplayName, oldValue, normalized);
        if (!result.Success)
        {
            SetStatusFromError(result.Error);
            return;
        }

        SelectedValue.Text = normalized;
        ValueInputText = string.Empty;
        SetStatus("Value renamed.", false);
        RefreshCommands();
    }

    private void RemoveValue()
    {
        if (SelectedKey == null || SelectedValue == null)
        {
            return;
        }

        var valueToRemove = SelectedValue;
        var index = SelectedKey.Values.IndexOf(valueToRemove);
        var result = _service.RemoveValue(SelectedKey.DisplayName, valueToRemove.Text);
        if (!result.Success)
        {
            SetStatusFromError(result.Error);
            return;
        }

        SelectedKey.Values.Remove(valueToRemove);
        SelectedValue = SelectedKey.Values.Count > 0
            ? SelectedKey.Values[Math.Min(index, SelectedKey.Values.Count - 1)]
            : null;

        SetStatus("Value removed.", false);
    }

    private bool CanAddKey()
    {
        var normalized = NormalizeInput(KeyInputText);
        return !string.IsNullOrWhiteSpace(normalized)
            && !Keys.Any(key => string.Equals(key.DisplayName, normalized, StringComparison.Ordinal));
    }

    private bool CanRenameKey()
    {
        if (SelectedKey == null)
        {
            return false;
        }

        var normalized = NormalizeInput(KeyInputText);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return false;
        }

        if (string.Equals(normalized, SelectedKey.DisplayName, StringComparison.Ordinal))
        {
            return false;
        }

        return !Keys.Any(key => string.Equals(key.DisplayName, normalized, StringComparison.Ordinal));
    }

    private bool CanRemoveKey() => SelectedKey != null;

    private bool CanAddValue()
    {
        if (SelectedKey == null)
        {
            return false;
        }

        var normalized = NormalizeInput(ValueInputText);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return false;
        }

        return !SelectedKey.Values.Any(value => string.Equals(value.Text, normalized, StringComparison.Ordinal));
    }

    private bool CanRenameValue()
    {
        if (SelectedKey == null || SelectedValue == null)
        {
            return false;
        }

        var normalized = NormalizeInput(ValueInputText);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return false;
        }

        if (string.Equals(normalized, SelectedValue.Text, StringComparison.Ordinal))
        {
            return false;
        }

        return !SelectedKey.Values.Any(value => string.Equals(value.Text, normalized, StringComparison.Ordinal));
    }

    private bool CanRemoveValue() => SelectedKey != null && SelectedValue != null;

    private void RefreshCommands()
    {
        AddKeyCommand.RaiseCanExecuteChanged();
        RenameKeyCommand.RaiseCanExecuteChanged();
        RemoveKeyCommand.RaiseCanExecuteChanged();
        AddValueCommand.RaiseCanExecuteChanged();
        RenameValueCommand.RaiseCanExecuteChanged();
        RemoveValueCommand.RaiseCanExecuteChanged();
    }

    private void SetStatus(string message, bool isError)
    {
        StatusMessage = message;
        IsError = isError;
    }

    private void SetStatusFromError(ErrorCode error)
    {
        var message = error switch
        {
            ErrorCode.EmptyKey => "Key cannot be empty.",
            ErrorCode.DuplicateKey => "Key already exists.",
            ErrorCode.KeyNotFound => "Key not found.",
            ErrorCode.EmptyValue => "Value cannot be empty.",
            ErrorCode.DuplicateValue => "Value already exists.",
            ErrorCode.ValueNotFound => "Value not found.",
            ErrorCode.SameName => "No changes detected.",
            _ => "Unknown error."
        };

        SetStatus(message, true);
    }

    private static string NormalizeInput(string? value) => value?.Trim() ?? string.Empty;
}
