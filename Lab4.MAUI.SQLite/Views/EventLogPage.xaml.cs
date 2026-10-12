using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    public sealed partial class EventLogPage : ContentPage
    {
        private readonly GameViewModel viewModel;

        public EventLogPage(GameViewModel viewModel)
        {
            this.viewModel = viewModel;
            InitializeComponent();
            BindingContext = viewModel;
        }

        private async void OnClearJournalClicked(object? sender, EventArgs e)
        {
            if (viewModel.IsBusy)
                return;
            var confirmed = await DisplayAlertAsync("Очистить журнал?",
                "Все записи журнала будут удалены. Хомяки и игровой прогресс сохранятся.",
                "Очистить", "Отмена");
            if (confirmed)
                await viewModel.ClearJournalAsync();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            viewModel.Update();
        }
    }
}
