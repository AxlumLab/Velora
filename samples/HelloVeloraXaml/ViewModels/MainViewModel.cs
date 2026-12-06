using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace HelloVeloraXaml.ViewModels;

public sealed class RelayCommand : ICommand
{
    private readonly Func<bool>? _canExecute;
    private readonly Action _execute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        return _canExecute?.Invoke() ?? true;
    }

    public void Execute(object? parameter)
    {
        _execute();
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}

public sealed class MainViewModel : INotifyPropertyChanged
{
    private bool? _isAgreed = true;
    private string _statusText = "就绪 / Ready";
    private int _submitCount;
    private string _userName = "Velora";

    public MainViewModel()
    {
        SubmitCommand = new RelayCommand(OnSubmit, () => !string.IsNullOrWhiteSpace(UserName) && IsAgreed == true);
    }

    public string HeaderText => $"Velora 编译期 XAML + 零反射绑定：{UserName}";

    public string UserName
    {
        get => _userName;
        set
        {
            if (_userName != value)
            {
                _userName = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HeaderText));
                ((RelayCommand)SubmitCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public bool? IsAgreed
    {
        get => _isAgreed;
        set
        {
            if (_isAgreed != value)
            {
                _isAgreed = value;
                OnPropertyChanged();
                ((RelayCommand)SubmitCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set
        {
            if (_statusText != value)
            {
                _statusText = value;
                OnPropertyChanged();
            }
        }
    }

    public ICommand SubmitCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnSubmit()
    {
        _submitCount++;
        StatusText = $"已提交 #{_submitCount}: {UserName}";
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}