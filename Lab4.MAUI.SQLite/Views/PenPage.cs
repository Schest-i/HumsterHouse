using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    public sealed class PenPage : HamsterListPage
    {
        public PenPage(GameViewModel viewModel, Func<int, Task> openHamster) : base(viewModel, openHamster)
        {
            Title = "Загон";
            var debug = new VerticalStackLayout
            {
                Spacing = 8,
                Children =
                {
                    GameUi.Text("Отладочные часы", 16),
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children =
                        {
                            GameUi.Button("+12 ч", "Advance12Command"),
                            GameUi.Button("+24 ч", "Advance24Command"),
                            GameUi.Button("Полночь", "MidnightCommand")
                        }
                    },
                    GameUi.Button("Сделать всех счастливыми", "MakeAllHappyCommand"),
                    GameUi.Button("Накормить и напоить всех", "FeedAndWaterAllCommand")
                }
            };
            debug.SetBinding(IsVisibleProperty, "DebugEnabled");
            var header = new VerticalStackLayout
            {
                Padding = 16,
                Spacing = 10,
                Children =
                {
                    GameUi.BoundText("Population", 16),
                    GameUi.BoundText("ClockText"),
                    GameUi.Button("Поймать хомяка", "CatchCommand"),
                    debug
                }
            };
            var list = GameUi.Hamsters("Alive");
            BindSelection(list);
            Content = GameUi.Layout(header, list);
        }
    }
}
