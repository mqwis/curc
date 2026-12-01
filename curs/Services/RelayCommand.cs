using System;
using System.Windows.Input;

namespace curs.Services;

/// <summary>
/// связывает действие с кнопкой
/// </summary>
public sealed class RelayCommand : ICommand
{
    private readonly Action action;

    public RelayCommand(Action action)
    {
        this.action = action;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    // разрешает выполнение команды
    public bool CanExecute(object? parameter)
    {
        return true;
    }

    // выполняет действие команды
    public void Execute(object? parameter)
    {
        action();
    }
}
