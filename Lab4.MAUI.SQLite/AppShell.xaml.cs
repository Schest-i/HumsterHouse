using Lab4.MAUI.SQLite.ViewModels;
using Lab4.MAUI.SQLite.Views;

namespace Lab4.MAUI.SQLite
{
    public partial class AppShell : Shell
    {
        private readonly GameViewModel viewModel;
        private readonly IServiceProvider services;
        private IDispatcherTimer? timer;
        private bool refreshing;
        public AppShell(GameViewModel viewModel, IServiceProvider services)
        {
            this.viewModel = viewModel;
            this.services = services;
            InitializeComponent();
            PenTab.Content = new PenPage(viewModel, OpenHamsterAsync);
            ArchiveTab.Content = new ArchivePage(viewModel, OpenHamsterAsync);
            EventsTab.Content = new EventLogPage(viewModel);
        }

        private async Task OpenHamsterAsync(int id)
        {
            var detail = services.GetRequiredService<HamsterDetailViewModel>();
            await detail.OpenAsync(id);
            await Navigation.PushAsync(new HamsterDetailPage(detail));
        }

        public void StartUpdates()
        {
            timer ??= Dispatcher.CreateTimer();
            if (!timer.IsRunning)
            {
                timer.Interval = TimeSpan.FromSeconds(15);
                timer.Tick -= OnTick;
                timer.Tick += OnTick;
                timer.Start();
            }

            OnTick(this, EventArgs.Empty);
        }

        public void StopUpdates()
        {
            timer?.Stop();
        }

        private async void OnTick(object? sender, EventArgs args)
        {
            if (refreshing)
                return;
            refreshing = true;
            try
            {
                await viewModel.RefreshAsync();
                if (Navigation.NavigationStack.LastOrDefault() is HamsterDetailPage page)
                    page.Refresh();
            }
            finally
            {
                refreshing = false;
            }
        }
    }
}
