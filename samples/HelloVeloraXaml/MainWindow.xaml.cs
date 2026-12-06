using System.Windows;
using HelloVeloraXaml.ViewModels;

namespace HelloVeloraXaml;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }

    public string GetTitleText()
    {
        return TitleText.Text;
    }

    public void SetNameInput(string value)
    {
        NameInput.Text = value;
    }

    public void TriggerSubmit()
    {
        SubmitButton.Command?.Execute(null);
    }

    public string GetStatusText()
    {
        return StatusText.Text;
    }
}