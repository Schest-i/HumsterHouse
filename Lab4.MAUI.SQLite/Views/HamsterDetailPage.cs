using Lab4.MAUI.SQLite.Configuration;
using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    public sealed class HamsterDetailPage : ContentPage
    {
        private readonly HamsterDetailViewModel viewModel;
        public HamsterDetailPage(HamsterDetailViewModel viewModel)
        {
            this.viewModel = viewModel;
            BindingContext = viewModel;
            Title = "Карточка хомяка";
            BackgroundColor = GameUi.Paper;
            var entry = new Entry
            {
                Placeholder = "Имя хомяка",
                MaxLength = GameRules.MaximumNameLength,
                TextColor = GameUi.Ink,
                BackgroundColor = Colors.White,
                AutomationId = "HamsterName"
            };
            entry.SetBinding(Entry.TextProperty, "Name", BindingMode.TwoWay);
            var care = new VerticalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    GameUi.Button("Покормить", "FeedCommand"),
                    GameUi.Button("Напоить", "WaterCommand"),
                    GameUi.Button("Поиграть", "PlayCommand")
                }
            };
            care.SetBinding(IsVisibleProperty, "IsAlive");
            var debug = GameUi.Button("Отладка: сделать несчастным", "MakeUnhappyCommand");
            debug.SetBinding(IsVisibleProperty, "DebugEnabled");
            care.Add(debug);
            var delete = new Button
            {
                Text = "Удалить из архива навсегда",
                BackgroundColor = Color.FromArgb("#A0382F"),
                TextColor = Colors.White,
                MinimumHeightRequest = 48
            };
            delete.SetBinding(IsVisibleProperty, "IsArchived");
            delete.Clicked += async (_, _) =>
            {
                if (await DisplayAlertAsync("Удаление записи",
                    "Удалить хомяка из архива? Связь с ним в родословной будет очищена.", "Удалить", "Отмена") &&
                    await viewModel.DeleteAsync())
                    await Navigation.PopAsync();
            };
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = 20,
                    Spacing = 16,
                    Children =
                    {
                        GameUi.BoundText("Hamster.Name", 28),
                        GameUi.BoundText("Hamster.Identity", 16),
                        GameUi.BoundText("Hamster.Stats", 16),
                        GameUi.BoundText("Hamster.Mood", 18),
                        GameUi.BoundText("Hamster.Care"),
                        GameUi.BoundText("Hamster.Pregnancy"),
                        GameUi.BoundText("Hamster.Parents"),
                        entry,
                        GameUi.Button("Сохранить имя", "SaveNameCommand"),
                        care,
                        delete,
                        GameUi.Status()
                    }
                }
            };
        }

        public Task RefreshAsync()
        {
            return viewModel.RefreshAsync();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await RefreshAsync();
        }
    }
}
