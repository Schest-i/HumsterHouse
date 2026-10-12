using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite.Views
{
    public sealed partial class ArchivePage : HamsterListPage
    {
        public ArchivePage(GameViewModel viewModel, Func<int, Task> openHamster) : base(viewModel, openHamster)
        {
            InitializeComponent();
            BindSelection(HamsterList);
        }
    }
}
