using Lab4.MAUI.SQLite.Services.Time;
using Lab4.MAUI.SQLite.Data;
using Microsoft.Extensions.Logging;
using Lab4.MAUI.SQLite.Services;
using Lab4.MAUI.SQLite.ViewModels;

namespace Lab4.MAUI.SQLite
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder.UseMauiApp<App>().ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });
#if DEBUG
            builder.Logging.AddDebug();
#endif
            builder.Services.AddSingleton<AppDatabase>();
            builder.Services.AddSingleton<IGameClock, GameClock>();
            builder.Services.AddSingleton<GeneticsService>();
            builder.Services.AddSingleton<BattleService>();
            builder.Services.AddSingleton<GameCycle>();
            builder.Services.AddSingleton<GameEngine>();
            builder.Services.AddSingleton<GameViewModel>();
            builder.Services.AddTransient<HamsterDetailViewModel>();
            builder.Services.AddSingleton<AppShell>();
            return builder.Build();
        }
    }
}
