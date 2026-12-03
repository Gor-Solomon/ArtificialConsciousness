using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Ac.Desktop.ViewModels.Mvvm
{
    /// <summary>
    /// A command that runs an asynchronous action. While it runs it cannot be started again, so a double click
    /// on Save does not save twice. The action must handle its own errors; tests call <see cref="ExecuteAsync"/>.
    /// </summary>
    public sealed class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> _execute;
        private readonly Func<bool>? _canExecute;
        private bool _isRunning;

        public AsyncRelayCommand(Func<Task> execute)
            : this(execute, null)
        {
        }

        public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute)
        {
            ArgumentNullException.ThrowIfNull(execute);

            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter)
        {
            return !_isRunning && (_canExecute == null || _canExecute());
        }

        /// <summary>Entry point for WPF. Awaits <see cref="ExecuteAsync"/>; the action reports its own errors.</summary>
        public async void Execute(object? parameter)
        {
            await ExecuteAsync();
        }

        public async Task ExecuteAsync()
        {
            if (!CanExecute(null))
            {
                return;
            }

            _isRunning = true;
            NotifyCanExecuteChanged();
            try
            {
                await _execute();
            }
            finally
            {
                _isRunning = false;
                NotifyCanExecuteChanged();
            }
        }

        public void NotifyCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
