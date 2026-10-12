using System.Windows.Input;

namespace Lab4.MAUI.SQLite.ViewModels
{
    public sealed class AsyncCommand : ICommand
    {
        private readonly Func<Task> action;
        public AsyncCommand(Func<Task> action)
        {
            this.action = action;
        }

        private bool running;
        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter)
        {
            return !running;
        }

        public async void Execute(object? parameter)
        {
            await ExecuteAsync();
        }

        public async Task ExecuteAsync()
        {
            if (running)
                return;
            running = true;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            try
            {
                await action();
            }
            finally
            {
                running = false;
                CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
