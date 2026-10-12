using Lab4.MAUI.SQLite.Models;
using Lab4.MAUI.SQLite.Services;

namespace Lab4.MAUI.SQLite.ViewModels
{
    public sealed class HamsterDetailViewModel : ObservableViewModel
    {
        private readonly GameEngine engine;
        private int id;
        private string name = string.Empty;
        private string persistedName = string.Empty;
        private string status = string.Empty;
        private HamsterRow? hamster;
        private bool busy;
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

        public bool IsBusy
        {
            get
            {
                return busy;
            }

            private set
            {
                Set(ref busy, value);
            }
        }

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

        public AsyncCommand SaveNameCommand { get; }
        public AsyncCommand FeedCommand { get; }
        public AsyncCommand WaterCommand { get; }
        public AsyncCommand PlayCommand { get; }
        public AsyncCommand MakeUnhappyCommand { get; }

        public HamsterDetailViewModel(GameEngine engine)
        {
            this.engine = engine;
            SaveNameCommand = Command(async () =>
            {
                await engine.RenameAsync(id, Name);
            }, resetName: true);
            FeedCommand = Command(async () =>
            {
                await engine.FeedAsync(id);
            });
            WaterCommand = Command(async () =>
            {
                await engine.WaterAsync(id);
            });
            PlayCommand = Command(async () =>
            {
                await engine.PlayAsync(id);
            });
            MakeUnhappyCommand = Command(async () =>
            {
#if DEBUG
                await engine.MakeUnhappyAsync(id);
#else
                await Task.CompletedTask;
#endif
            });
        }

        private AsyncCommand Command(Func<Task> action, bool resetName = false)
        {
            return new(async () =>
            {
                if (IsBusy)
                    return;
                IsBusy = true;
                try
                {
                    Status = string.Empty;
                    await action();
                    await LoadAsync(resetName);
                }
                finally
                {
                    IsBusy = false;
                }
            }, e => Status = e.Message);
        }

        public async Task OpenAsync(int hamsterId)
        {
            id = hamsterId;
            await RefreshAsync();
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

        private async Task LoadAsync(bool resetName = false)
        {
            var snapshot = await engine.GetSnapshotAsync();
            var record = snapshot.Hamsters.FirstOrDefault(h => h.Id == id);
            if (record is null)
            {
                Hamster = null;
                Status = "Хомяк больше не существует.";
                return;
            }

            Hamster = new HamsterRow(record, snapshot.Now, snapshot.Pregnancies.FirstOrDefault(p => p.MotherId == id && p.Status == PregnancyStatus.Active));
            // Periodic refresh must not overwrite an unsaved name being typed.
            if (resetName || Name == persistedName)
                Name = record.Name;
            persistedName = record.Name;
        }

        public async Task<bool> DeleteAsync()
        {
            if (IsBusy)
                return false;
            IsBusy = true;
            try
            {
                await engine.DeleteArchivedAsync(id);
                return true;
            }
            catch (Exception e)
            {
                Status = e.Message;
                return false;
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
