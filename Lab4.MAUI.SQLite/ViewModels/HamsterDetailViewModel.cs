using Lab4.MAUI.SQLite.Models;
using Lab4.MAUI.SQLite.Services;

namespace Lab4.MAUI.SQLite.ViewModels
{
    public sealed class HamsterDetailViewModel : ObservableViewModel
    {
        private readonly GameEngine engine;
        private readonly GameViewModel game;
        private int id;
        private string name = string.Empty;
        private string persistedName = string.Empty;
        private HamsterRow? hamster;

        public string Name
        {
            get
            {
                return name;
            }
            set
            {
                Set(ref name, value);
            }
        }

        public HamsterRow? Hamster
        {
            get
            {
                return hamster;
            }
            private set
            {
                Set(ref hamster, value);
                Changed(nameof(IsAlive));
                Changed(nameof(IsArchived));
            }
        }

        public bool IsAlive
        {
            get
            {
                return Hamster?.IsAlive == true;
            }
        }

        public bool IsArchived
        {
            get
            {
                return Hamster is not null && !Hamster.IsAlive;
            }
        }

        public AsyncCommand SaveNameCommand { get; }
        public AsyncCommand FeedCommand { get; }
        public AsyncCommand WaterCommand { get; }
        public AsyncCommand PlayCommand { get; }
        public AsyncCommand? MakeUnhappyCommand { get; }

        public HamsterDetailViewModel(GameEngine engine, GameViewModel game)
        {
            this.engine = engine;
            this.game = game;
            SaveNameCommand = new AsyncCommand(SaveNameAsync);
            FeedCommand = new AsyncCommand(FeedAsync);
            WaterCommand = new AsyncCommand(WaterAsync);
            PlayCommand = new AsyncCommand(PlayAsync);
#if DEBUG
            MakeUnhappyCommand = new AsyncCommand(MakeUnhappyAsync);
#endif
        }

        public async Task OpenAsync(int hamsterId)
        {
            id = hamsterId;
            await game.RefreshAsync();
            Refresh();
        }

        public void Refresh()
        {
            if (!IsBusy)
                Load();
        }

        private Task SaveNameAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.RenameAsync(id, Name);
                game.Update();
                Load(resetName: true);
            });
        }

        private Task FeedAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.FeedAsync(id);
                game.Update();
                Load();
            });
        }

        private Task WaterAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.WaterAsync(id);
                game.Update();
                Load();
            });
        }

        private Task PlayAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.PlayAsync(id);
                game.Update();
                Load();
            });
        }

#if DEBUG
        private Task MakeUnhappyAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.MakeUnhappyAsync(id);
                game.Update();
                Load();
            });
        }
#endif

        private void Load(bool resetName = false)
        {
            var snapshot = game.Snapshot;
            if (snapshot is null)
                return;
            var record = snapshot.Hamsters.FirstOrDefault(h => h.Id == id);
            if (record is null)
            {
                Hamster = null;
                Status = "Хомяк больше не находится в игре.";
                return;
            }

            Hamster = new HamsterRow(record, snapshot.Now, snapshot.Pregnancies.FirstOrDefault(p =>
                p.MotherId == id && p.Status == PregnancyStatus.Active));
            // Periodic refresh must not overwrite an unsaved name being typed.
            if (resetName || Name == persistedName)
                Name = record.Name;
            persistedName = record.Name;
        }

        public Task<bool> ReleaseAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.ReleaseAsync(id);
                game.Update();
            });
        }

        public Task<bool> DeleteAsync()
        {
            return RunAsync(async () =>
            {
                Status = string.Empty;
                await engine.DeleteArchivedAsync(id);
                game.Update();
            });
        }
    }
}
