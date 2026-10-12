using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    public sealed class ArchivePage : HamsterListPage
    {
        public ArchivePage(GameViewModel viewModel, Func<int, Task> openHamster) : base(viewModel, openHamster)
        {
            Title = "Архив";
            var list = GameUi.Hamsters("Archived");
            BindSelection(list);
            Content = GameUi.Layout(new VerticalStackLayout
            {
                Padding = 16,
                Spacing = 10,
                Children =
                {
                    GameUi.Text("История поколений", 25)
                }
            }, list);
        }
    }
}
