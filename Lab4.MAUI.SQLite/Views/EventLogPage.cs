using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    public sealed class EventLogPage : ContentPage
    {
        private readonly GameViewModel viewModel;
        public EventLogPage(GameViewModel viewModel)
        {
            this.viewModel = viewModel;
            Title = "Журнал";
            BindingContext = viewModel;
            BackgroundColor = GameUi.Paper;
            var list = new CollectionView
            {
                Margin = new Thickness(16, 0),
                EmptyView = GameUi.Text("Событий пока нет."),
                ItemTemplate = new DataTemplate(() => new VerticalStackLayout
                {
                    Spacing = 5,
                    Padding = new Thickness(0, 10),
                    Children =
                    {
                        GameUi.BoundText("Time", 12),
                        GameUi.BoundText("Description", 16),
                        new BoxView
                        {
                            HeightRequest = 1,
                            Color = Color.FromArgb("#DAD3C6")
                        }
                    }
                })
            };
            list.SetBinding(ItemsView.ItemsSourceProperty, "Events");
            Content = GameUi.Layout(new VerticalStackLayout
            {
                Padding = 16,
                Spacing = 10,
                Children =
                {
                    GameUi.Text("Журнал событий", 25),
                    GameUi.Text("Последние 200 событий · Новые сверху"),
                    GameUi.Button("Обновить", "RefreshCommand")
                }
            }, list);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await viewModel.RefreshAsync();
        }
    }
}
