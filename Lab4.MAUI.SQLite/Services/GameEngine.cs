using Lab4.MAUI.SQLite.Services.Time;
using Lab4.MAUI.SQLite.Data;
using Lab4.MAUI.SQLite.Configuration;
using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.Services
{
    public sealed class GameEngine
    {
        private readonly AppDatabase database;
        private readonly IGameClock clock;
        private readonly GeneticsService genetics;
        private readonly GameCycle cycle;
        private readonly SemaphoreSlim processingLock = new(1, 1);

        public GameEngine(AppDatabase database, IGameClock clock, GeneticsService genetics, GameCycle cycle)
        {
            this.database = database;
            this.clock = clock;
            this.genetics = genetics;
            this.cycle = cycle;
        }

        public GameSnapshot? Snapshot { get; private set; }

        public Task RefreshAsync()
        {
            return RunGameOperationAsync();
        }

        public Task CatchAsync()
        {
            return RunGameOperationAsync(async s =>
            {
                var hamster = genetics.Catch(s.Now);
                await database.SaveHamsterAsync(hamster);
                s.Hamsters.Add(hamster);
                s.Log(GameEventType.Catch, $"Пойман хомяк {hamster.Name} (#{hamster.Id}).", hamster.Id);
            });
        }

        public Task RenameAsync(int id, string name)
        {
            return RunGameOperationAsync(s =>
            {
                name = name.Trim();
                if (name.Length == 0 || name.Length > GameRules.MaximumNameLength)
                    throw new InvalidOperationException($"Имя должно содержать от 1 до {GameRules.MaximumNameLength} символов.");
                s.Find(id).Name = name;
                return Task.CompletedTask;
            });
        }

        public Task FeedAsync(int id)
        {
            return CareAsync(id, true);
        }

        public Task WaterAsync(int id)
        {
            return CareAsync(id, false);
        }

        public Task FeedAndWaterAllAsync()
        {
            return RunGameOperationAsync(s =>
            {
                foreach (var hamster in s.Hamsters.Where(h => h.IsActive))
                {
                    ApplyCare(s, hamster, true);
                    ApplyCare(s, hamster, false);
                }

                return Task.CompletedTask;
            });
        }

        public Task PlayAsync(int id)
        {
            return RunGameOperationAsync(s =>
            {
                var hamster = s.FindAlive(id);
                hamster.Happiness = Math.Min(100, hamster.Happiness + GameRules.PlayingHappiness);
                hamster.LastPlayedAt = s.Now;
                s.Log(GameEventType.Playing, $"С {hamster.Name} (#{id}) поиграли.", id);
                return Task.CompletedTask;
            });
        }

        private Task CareAsync(int id, bool food)
        {
            return RunGameOperationAsync(s =>
            {
                var hamster = s.FindAlive(id);
                ApplyCare(s, hamster, food);
                return Task.CompletedTask;
            });
        }

        private static void ApplyCare(Simulation simulation, Hamster hamster, bool food)
        {
            if (food)
                hamster.LastFedAt = simulation.Now;
            else
                hamster.LastWateredAt = simulation.Now;

            simulation.Log(food ? GameEventType.Feeding : GameEventType.Watering,
                $"{hamster.Name} (#{hamster.Id}): {(food ? "покормлен" : "напоен")}.", hamster.Id);
        }

        public Task ReleaseAsync(int id)
        {
            return RunGameOperationAsync(s =>
            {
                var hamster = s.FindAlive(id);
                hamster.IsReleased = true;
                foreach (var pregnancy in s.Pregnancies.Where(p => p.Status == PregnancyStatus.Active &&
                    (p.MotherId == id || p.FatherId == id)))
                    pregnancy.Status = PregnancyStatus.Cancelled;
                s.Log(GameEventType.Release, $"Хомяк {hamster.Name} (#{id}) выпущен из загона.", id);
                return Task.CompletedTask;
            });
        }

        public Task ClearArchiveAsync()
        {
            return RunGameOperationAsync(async s =>
            {
                var parents = s.Pregnancies.Where(p => p.Status == PregnancyStatus.Active)
                    .SelectMany(p => new[] { p.MotherId, p.FatherId }).ToHashSet();
                var ids = s.Hamsters.Where(h => !h.IsAlive && !h.IsReleased && !parents.Contains(h.Id))
                    .Select(h => h.Id).ToHashSet();
                foreach (var hamster in s.Hamsters)
                {
                    if (hamster.MotherId.HasValue && ids.Contains(hamster.MotherId.Value))
                        hamster.MotherId = null;
                    if (hamster.FatherId.HasValue && ids.Contains(hamster.FatherId.Value))
                        hamster.FatherId = null;
                }

                foreach (var entry in s.Events)
                {
                    if (entry.HamsterId.HasValue && ids.Contains(entry.HamsterId.Value))
                        entry.HamsterId = null;
                }

                await database.DeleteArchivedHamstersAsync(ids);
                s.Hamsters.RemoveAll(h => ids.Contains(h.Id));
                s.Pregnancies.RemoveAll(p => ids.Contains(p.MotherId) || ids.Contains(p.FatherId));
            });
        }

        public Task ClearJournalAsync()
        {
            return RunGameOperationAsync(async s =>
            {
                await database.ClearEventsAsync();
                s.Events.Clear();
            });
        }

        public Task DeleteArchivedAsync(int id)
        {
            return RunGameOperationAsync(async s =>
            {
                var hamster = s.Find(id);
                if (hamster.IsAlive)
                    throw new InvalidOperationException("Удалять можно только хомяков из архива.");
                if (s.Pregnancies.Any(p => p.Status == PregnancyStatus.Active && (p.MotherId == id || p.FatherId == id)))
                    throw new InvalidOperationException("Запись родителя нужна до завершения беременности.");
                foreach (var child in s.Hamsters)
                {
                    if (child.MotherId == id)
                        child.MotherId = null;
                    if (child.FatherId == id)
                        child.FatherId = null;
                }

                foreach (var pregnancy in s.Pregnancies.Where(p => p.MotherId == id || p.FatherId == id).ToList())
                {
                    await database.DeletePregnancyAsync(pregnancy);
                    s.Pregnancies.Remove(pregnancy);
                }

                foreach (var entry in s.Events.Where(e => e.HamsterId == id))
                    entry.HamsterId = null;
                await database.ClearHamsterEventReferencesAsync(id);
                await database.DeleteHamsterAsync(hamster);
                s.Hamsters.Remove(hamster);
            });
        }

#if DEBUG
        public Task MakeAllHappyAsync()
        {
            return RunGameOperationAsync(s =>
            {
                foreach (var hamster in s.Hamsters.Where(h => h.IsActive))
                {
                    hamster.Happiness = 100;
                    hamster.LastPlayedAt = s.Now;
                }
                return Task.CompletedTask;
            });
        }

        public Task AdvanceAsync(TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero || duration > TimeSpan.FromDays(30))
                throw new ArgumentOutOfRangeException(nameof(duration));
            return RunGameOperationAsync(advanceSeconds: (long)duration.TotalSeconds);
        }

        public Task MakeUnhappyAsync(int id)
        {
            return RunGameOperationAsync(s =>
            {
                s.FindAlive(id).Happiness = 0;
                return Task.CompletedTask;
            });
        }

        public async Task AdvanceToMidnightAsync()
        {
            await RefreshAsync();
            var now = Snapshot!.Now;
            await AdvanceAsync(cycle.NextMidnight(now) - now + TimeSpan.FromSeconds(1));
        }

#endif
        private async Task RunGameOperationAsync(Func<Simulation, Task>? action = null, long advanceSeconds = 0)
        {
            await processingLock.WaitAsync();
            try
            {
                GameSnapshot snapshot = null!;
                await database.RunInTransactionAsync(async () =>
                {
                    var state = await database.GetGameStateAsync();
                    if (state is null)
                    {
                        var initialTime = clock.UtcNow;
                        state = new GameState
                        {
                            LastProcessedAt = initialTime,
                            NextBreedingCheckAt = initialTime + GameRules.BreedingInterval
                        };
                    }

                    state.DebugTimeOffset = checked(state.DebugTimeOffset + advanceSeconds);
                    var now = clock.UtcNow.AddSeconds(state.DebugTimeOffset);
                    // A backwards device-clock change must not replay earlier events.
                    if (now < state.LastProcessedAt)
                        now = state.LastProcessedAt;
                    var hamsters = await database.GetHamstersAsync();
                    var pregnancies = await database.GetPregnanciesAsync();
                    var simulation = new Simulation(database, state, now, hamsters, pregnancies);
                    await Task.Run(() => cycle.ProcessAsync(simulation));
                    if (action is not null)
                        await action(simulation);
                    await database.UpdateHamstersAsync(simulation.Hamsters);
                    await database.UpdatePregnanciesAsync(simulation.Pregnancies);
                    await database.SaveEventsAsync(simulation.Events);
                    state.LastProcessedAt = now;
                    await database.SaveGameStateAsync(state);
                    snapshot = new GameSnapshot(now,
                        simulation.Hamsters.Where(h => !h.IsReleased).ToList(),
                        simulation.Pregnancies, await database.GetEventsAsync(), state.DebugTimeOffset);
                });
                Snapshot = snapshot;
            }
            finally
            {
                processingLock.Release();
            }
        }

    }
}
