using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace HelloMvvmXaml.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private bool _canSubmit = true;
    private string _statusMessage = "Ready";
    private string _userName = "Velora";

    public MainViewModel()
    {
        SubmitCommand = new RelayCommand(
            () =>
            {
                SubmitCount++;
                OnPropertyChanged(nameof(ButtonLabel));
                StatusMessage = $"Submitted #{SubmitCount} for {_userName}";
                Items.Add(StatusMessage);
            },
            () => _canSubmit);
    }

    public string UserName
    {
        get => _userName;
        set
        {
            if (_userName == value) return;

            _userName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HeaderText));
        }
    }

    public string HeaderText => $"Welcome, {_userName}!";

    public bool CanSubmit
    {
        get => _canSubmit;
        set
        {
            if (_canSubmit == value) return;

            _canSubmit = value;
            OnPropertyChanged();
            SubmitCommand.RaiseCanExecuteChanged();
        }
    }

    public int SubmitCount { get; private set; }

    public string ButtonLabel => $"Submit ({SubmitCount})";

    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (_statusMessage == value) return;

            _statusMessage = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<string> Items { get; } = ["Item 1", "Item 2"];

    public RelayCommand SubmitCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class RelayCommand(Action execute, Func<bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        return canExecute?.Invoke() ?? true;
    }

    public void Execute(object? parameter)
    {
        execute();
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}