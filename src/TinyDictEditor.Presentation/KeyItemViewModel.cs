using System.Collections.ObjectModel;
using TinyDictEditor.Mvvm;

namespace TinyDictEditor.Presentation;

public sealed class KeyItemViewModel : ObservableObject
{
    private string _displayName;

    public KeyItemViewModel(string displayName, IEnumerable<string> values)
    {
        _displayName = displayName;
        Values = new ObservableCollection<ValueItemViewModel>(values.Select(value => new ValueItemViewModel(value)));
    }

    public string DisplayName
    {
        get => _displayName;
        set => SetProperty(ref _displayName, value);
    }

    public ObservableCollection<ValueItemViewModel> Values { get; }

    public override string ToString() => DisplayName;
}
