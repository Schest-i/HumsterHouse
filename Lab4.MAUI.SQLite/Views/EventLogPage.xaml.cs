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

        protected override void OnAppearing()
        {
            base.OnAppearing();
            viewModel.Update();
        }
    }
}
