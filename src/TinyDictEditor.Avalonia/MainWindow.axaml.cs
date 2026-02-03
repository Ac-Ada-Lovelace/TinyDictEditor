using Avalonia.Controls;
using TinyDictEditor.Presentation;

namespace TinyDictEditor.Avalonia;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = MainViewModel.CreateWithSampleData();
    }
}
