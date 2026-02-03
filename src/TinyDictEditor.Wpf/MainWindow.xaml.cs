using System.Windows;
using TinyDictEditor.Presentation;

namespace TinyDictEditor.Wpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = MainViewModel.CreateWithSampleData();
    }
}
