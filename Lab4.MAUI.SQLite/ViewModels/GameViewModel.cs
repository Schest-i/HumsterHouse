using System.Collections.ObjectModel;
using Lab4.MAUI.SQLite.Models;
using Lab4.MAUI.SQLite.Services;

namespace Lab4.MAUI.SQLite.ViewModels
{
    public sealed class GameViewModel : ObservableViewModel
    {
        private readonly GameEngine engine;
        private string clockText = string.Empty;
        private string population = "Загон пуст";

        public string ClockText
        {
            get
            {
                return clockText;
            }
            private set
            {
                Set(ref clockText, value);
            }
        }

        public string Population
        {
            get
            {
                return population;
            }
            private set
            {
                Set(ref population, value);
            }
        }

        public GameSnapshot? Snapshot
        {
            get
            {
                return engine.Snapshot;
            }
        }

        public ObservableCollection<HamsterRow> Alive { get; private set; } = [];
        public ObservableCollection<HamsterRow> Archived { get; private set; } = [];
        public ObservableCollection<EventRow> Events { get; private set; } = [];
        public AsyncCommand RefreshCommand { get; }
        public AsyncCommand CatchCommand { get; }
        public AsyncCommand FeedAndWaterAllCommand { get; }
        public AsyncCommand? Advance1Command { get; }
        public AsyncCommand? Advance4Command { get; }
        public AsyncCommand? MidnightCommand { get; }
        public AsyncCommand? MakeAllHappyCommand { get; }

        public GameViewModel(GameEngine engine)
        {
            this.engine = engine;
            RefreshCommand = new AsyncCommand(RefreshAsync);
            CatchCommand = new AsyncCommand(CatchAsync);
            FeedAndWaterAllCommand = new AsyncCommand(FeedAndWaterAllAsync);
#if DEBUG
            Advance1Command = new AsyncCommand(Advance1Async);
            Advance4Command = new AsyncCommand(Advance4Async);
            MidnightCommand = new AsyncCommand(AdvanceToMidnightAsync);
            MakeAllHappyCommand = new AsyncCommand(MakeAllHappyAsync);
#endif
        }

        public Task RefreshAsync()
        {
            return RunAsync(async () =>
            {
                await engine.RefreshAsync();
                Update();
            });
        }

        public Task ClearArchiveAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.ClearArchiveAsync();
                Update();
                if (Archived.Count > 0)
                    Status = $"Сохранены родители активных беременностей: {Archived.Count}.";
            });
        }

        public Task ClearJournalAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.ClearJournalAsync();
                Update();
            });
        }

        private Task CatchAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.CatchAsync();
                Update();
            });
        }

        private Task FeedAndWaterAllAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.FeedAndWaterAllAsync();
                Update();
            });
        }

#if DEBUG
        private Task Advance1Async()
        {
            return AdvanceAsync(1);
        }

        private Task Advance4Async()
        {
            return AdvanceAsync(4);
        }

        private Task AdvanceAsync(int hours)
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.AdvanceAsync(TimeSpan.FromHours(hours));
                Update();
            });
        }

        private Task AdvanceToMidnightAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.AdvanceToMidnightAsync();
                Update();
            });
        }

        private Task MakeAllHappyAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.MakeAllHappyAsync();
                Update();
            });
        }
#endif

        public void Update()
        {
            var snapshot = Snapshot;
            if (snapshot is null)
                return;
            var pregnancies = snapshot.Pregnancies.Where(p => p.Status == PregnancyStatus.Active)
                .GroupBy(p => p.MotherId).ToDictionary(group => group.Key, group => group.First());
            Alive = new ObservableCollection<HamsterRow>(snapshot.Hamsters.Where(h => h.IsAlive)
                .Select(h => new HamsterRow(h, snapshot.Now, pregnancies.GetValueOrDefault(h.Id))));
            Archived = new ObservableCollection<HamsterRow>(snapshot.Hamsters.Where(h => !h.IsAlive)
                .Select(h => new HamsterRow(h, snapshot.Now, null)));
            Events = new ObservableCollection<EventRow>(snapshot.Events.Select(e => new EventRow(e)));
            Changed(nameof(Alive));
            Changed(nameof(Archived));
            Changed(nameof(Events));
            Population = $"В загоне: {Alive.Count} · В архиве: {Archived.Count}";
            ClockText = $"Игровое время: {snapshot.Now.ToLocalTime():dd.MM.yyyy HH:mm}" +
                (snapshot.DebugTimeOffset == 0 ? "" : $" · Сдвиг +{snapshot.DebugTimeOffset / 3600.0:0.#} ч");
        }

    }
}
