using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    public sealed partial class HamsterDetailPage : ContentPage
    {
        private readonly HamsterDetailViewModel viewModel;

        public HamsterDetailPage(HamsterDetailViewModel viewModel)
        {
            this.viewModel = viewModel;
            InitializeComponent();
            BindingContext = viewModel;
        }

        private async void OnReleaseClicked(object? sender, EventArgs args)
        {
            if (viewModel.IsBusy)
                return;
            var confirmed = await DisplayAlertAsync("Выпустить хомяка",
                "Хомяк покинет загон и перестанет участвовать в игре. Связанные беременности будут отменены. Вернуть его нельзя.",
                "Выпустить", "Отмена");
            if (confirmed && await viewModel.ReleaseAsync())
            {
                await Navigation.PopAsync();
            }
        }

        private async void OnDeleteClicked(object? sender, EventArgs args)
        {
            if (viewModel.IsBusy)
                return;
            var confirmed = await DisplayAlertAsync("Удаление записи",
                "Удалить хомяка из архива? Связь с ним в родословной будет очищена.", "Удалить", "Отмена");
            if (confirmed && await viewModel.DeleteAsync())
            {
                await Navigation.PopAsync();
            }
        }

        public void Refresh()
        {
            viewModel.Refresh();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Refresh();
        }
    }
}
