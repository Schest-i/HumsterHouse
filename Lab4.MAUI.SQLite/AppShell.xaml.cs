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
            SetValue(Shell.TabBarBackgroundColorProperty, GameUi.Paper);
            SetValue(Shell.TabBarForegroundColorProperty, GameUi.Green);
            SetValue(Shell.TabBarUnselectedColorProperty, GameUi.Ink);
            SetValue(Shell.BackgroundColorProperty, GameUi.Paper);
            SetValue(Shell.TitleColorProperty, GameUi.Ink);
            var tabs = new TabBar();
            tabs.Items.Add(new ShellContent { Title = "Загон", Route = "pen", Content = new PenPage(viewModel, OpenHamsterAsync) });
            tabs.Items.Add(new ShellContent { Title = "Архив", Route = "archive", Content = new ArchivePage(viewModel, OpenHamsterAsync) });
            tabs.Items.Add(new ShellContent { Title = "Журнал", Route = "events", Content = new EventLogPage(viewModel) });
            Items.Add(tabs);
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
                    await page.RefreshAsync();
            }
            finally
            {
                refreshing = false;
            }
        }
    }
}
