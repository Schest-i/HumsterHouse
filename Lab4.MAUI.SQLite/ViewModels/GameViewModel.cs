using System.Collections.ObjectModel;
using Lab4.MAUI.SQLite.Models;
using Lab4.MAUI.SQLite.Services;

namespace Lab4.MAUI.SQLite.ViewModels
{
    public sealed class GameViewModel : ObservableViewModel
    {
        private readonly GameEngine engine;
        private bool isBusy;
        private string status = string.Empty;
        private string clockText = string.Empty;
        private string population = "Загон пуст";
        public bool IsBusy
        {
            get
            {
                return isBusy;
            }

            private set
            {
                Set(ref isBusy, value);
            }
        }

        public string Status
        {
            get
            {
                return status;
            }

            private set
            {
                Set(ref status, value);
            }
        }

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

        public ObservableCollection<HamsterRow> Alive { get; } = [];
        public ObservableCollection<HamsterRow> Archived { get; } = [];
        public ObservableCollection<EventRow> Events { get; } = [];
        public AsyncCommand RefreshCommand { get; }
        public AsyncCommand CatchCommand { get; }
        public AsyncCommand FeedAndWaterAllCommand { get; }
        public AsyncCommand Advance12Command { get; }
        public AsyncCommand Advance24Command { get; }
        public AsyncCommand MidnightCommand { get; }
        public AsyncCommand MakeAllHappyCommand { get; }

        public bool DebugEnabled
        {
            get
            {
#if DEBUG
                return true;
#else
                return false;
#endif
            }
        }

        public GameViewModel(GameEngine engine)
        {
            this.engine = engine;
            RefreshCommand = Command(RefreshAsync);
            CatchCommand = Command(() => PerformAsync(async () =>
            {
                await engine.CatchAsync();
            }));
            FeedAndWaterAllCommand = Command(() => PerformAsync(async () =>
            {
                await engine.FeedAndWaterAllAsync();
            }));
            Advance12Command = Command(() => AdvanceAsync(12));
            Advance24Command = Command(() => AdvanceAsync(24));
            MidnightCommand = Command(() => PerformAsync(async () =>
            {
#if DEBUG
                await engine.AdvanceToMidnightAsync();
#else
                await Task.CompletedTask;
#endif
            }));
            MakeAllHappyCommand = Command(() => PerformAsync(async () =>
            {
#if DEBUG
                await engine.MakeAllHappyAsync();
#else
                await Task.CompletedTask;
#endif
            }));
        }

        private AsyncCommand Command(Func<Task> action)
        {
            return new(action, e => Status = e.Message);
        }

        public async Task RefreshAsync()
        {
            if (IsBusy)
                return;
            IsBusy = true;
            try
            {
                await LoadAsync();
            }
            catch (Exception e)
            {
                Status = e.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task PerformAsync(Func<Task> action)
        {
            if (IsBusy)
                return;
            IsBusy = true;
            try
            {
                Status = string.Empty;
                await action();
                await LoadAsync();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private Task AdvanceAsync(int hours)
        {
            return PerformAsync(async () =>
            {
#if DEBUG
                await engine.AdvanceAsync(TimeSpan.FromHours(hours));
#else
                await Task.CompletedTask;
#endif
            });
        }

        private async Task LoadAsync()
        {
            var snapshot = await engine.GetSnapshotAsync();
            Replace(Alive, snapshot.Hamsters.Where(h => h.IsAlive).Select(h => CreateRow(h, snapshot)));
            Replace(Archived, snapshot.Hamsters.Where(h => !h.IsAlive).Select(h => CreateRow(h, snapshot)));
            Replace(Events, snapshot.Events.Select(e => new EventRow(e)));
            Population = $"В загоне: {Alive.Count} · В архиве: {Archived.Count}";
            ClockText = $"Игровое время: {snapshot.Now.ToLocalTime():dd.MM.yyyy HH:mm}" +
                (snapshot.DebugTimeOffset == 0 ? "" : $" · Сдвиг +{snapshot.DebugTimeOffset / 3600.0:0.#} ч");
        }

        private static HamsterRow CreateRow(Hamster hamster, GameSnapshot snapshot)
        {
            var pregnancy = snapshot.Pregnancies.FirstOrDefault(p =>
                p.MotherId == hamster.Id && p.Status == PregnancyStatus.Active);
            return new HamsterRow(hamster, snapshot.Now, pregnancy);
        }

        private static void Replace<T>(ObservableCollection<T> collection, IEnumerable<T> items)
        {
            collection.Clear();
            foreach (var item in items)
                collection.Add(item);
        }
    }
}
