using TinyDictEditor.Mvvm;

namespace TinyDictEditor.Presentation;

public sealed class ValueItemViewModel : ObservableObject
{
    private string _text;

    public ValueItemViewModel(string text)
    {
        _text = text;
    }

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    public override string ToString() => Text;
}
