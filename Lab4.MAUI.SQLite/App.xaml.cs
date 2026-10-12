using Microsoft.Extensions.DependencyInjection;

namespace Lab4.MAUI.SQLite
{
    public partial class App : Application
    {
        private readonly IServiceProvider services;
        public App(IServiceProvider services)
        {
            this.services = services;
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var shell = services.GetRequiredService<AppShell>();
            var window = new Window(shell);
            window.Activated += (_, _) => shell.StartUpdates();
            window.Resumed += (_, _) => shell.StartUpdates();
            window.Stopped += (_, _) => shell.StopUpdates();
            window.Destroying += (_, _) => shell.StopUpdates();
            return window;
        }
    }
}
