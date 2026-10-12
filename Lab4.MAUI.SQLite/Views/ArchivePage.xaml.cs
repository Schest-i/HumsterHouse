using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    public sealed partial class ArchivePage : HamsterListPage
    {
        private async void OnClearArchiveClicked(object? sender, EventArgs e)
        {
            if (ViewModel.IsBusy)
                return;
            var confirmed = await DisplayAlertAsync("Очистить архив?",
                "Записи из архива будут удалены, а ссылки на них в родословной очищены. Родители активных беременностей останутся до рождения потомства.",
                "Очистить", "Отмена");
            if (confirmed)
                await ViewModel.ClearArchiveAsync();
        }

        public ArchivePage(GameViewModel viewModel, Func<int, Task> openHamster) : base(viewModel, openHamster)
        {
            InitializeComponent();
            BindSelection(HamsterList);
        }
    }
}
