using System.Windows.Input;

namespace FreightCore.Desktop.Learning;

/// <summary>Small teaching implementation of ICommand for the manual MVVM example.</summary>
public sealed class ManualRelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canExecute?.Invoke(parameter) ?? true;

    public void Execute(object? parameter) => execute(parameter);

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
