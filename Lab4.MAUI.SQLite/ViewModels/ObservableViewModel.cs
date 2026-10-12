using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Lab4.MAUI.SQLite.ViewModels
{
    public abstract class ObservableViewModel : INotifyPropertyChanged
    {
        private bool isBusy;
        private string status = string.Empty;

        public bool IsBusy
        {
            get
            {
                return isBusy;
            }
            private set
            {
                Set(ref isBusy, value);
            }
        }

        public string Status
        {
            get
            {
                return status;
            }
            protected set
            {
                Set(ref status, value);
            }
        }

        public bool DebugEnabled
        {
            get
            {
#if DEBUG
                return true;
#else
                return false;
#endif
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected async Task<bool> RunAsync(Func<Task> action)
        {
            if (IsBusy)
                return false;
            IsBusy = true;
            try
            {
                await action();
                return true;
            }
            catch (Exception e)
            {
                Status = e.Message;
                return false;
            }
            finally
            {
                IsBusy = false;
            }
        }

        protected void Changed([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;
            field = value;
            Changed(name);
            return true;
        }
    }
}
