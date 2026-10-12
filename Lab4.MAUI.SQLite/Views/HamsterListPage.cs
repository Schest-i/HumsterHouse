using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    public abstract class HamsterListPage : ContentPage
    {
        private readonly Func<int, Task> openHamster;
        private bool navigating;
        protected readonly GameViewModel ViewModel;
        protected HamsterListPage(GameViewModel viewModel, Func<int, Task> openHamster)
        {
            ViewModel = viewModel;
            this.openHamster = openHamster;
            BindingContext = viewModel;
            BackgroundColor = GameUi.Paper;
        }

        protected void BindSelection(CollectionView list)
        {
            list.SelectionChanged += async (_, e) =>
            {
                var hamster = e.CurrentSelection.FirstOrDefault() as HamsterRow;
                list.SelectedItem = null;
                if (hamster is null || navigating)
                    return;
                navigating = true;
                try
                {
                    await openHamster(hamster.Id);
                }
                catch (Exception error)
                {
                    await DisplayAlertAsync("Не удалось открыть карточку", error.Message, "ОК");
                }
                finally
                {
                    navigating = false;
                }
            };
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await ViewModel.RefreshAsync();
        }
    }
}
