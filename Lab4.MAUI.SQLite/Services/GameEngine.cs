using Lab4.MAUI.SQLite.Services.Time;
using Lab4.MAUI.SQLite.Data;
using Lab4.MAUI.SQLite.Configuration;
using SQLite;
using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.Services
{
    public sealed class GameEngine
    {
        private readonly AppDatabase database;
        private readonly IGameClock clock;
        private readonly GeneticsService genetics;
        private readonly BattleService battles;
        private readonly SemaphoreSlim processingLock = new(1, 1);

        public GameEngine(AppDatabase database, IGameClock clock, GeneticsService genetics, BattleService battles)
        {
            this.database = database;
            this.clock = clock;
            this.genetics = genetics;
            this.battles = battles;
        }

        public Task<GameSnapshot> GetSnapshotAsync()
        {
            return ExecuteAsync(s => new GameSnapshot(
                s.Now,
                s.Hamsters,
                s.Pregnancies,
                s.Db.Table<GameEvent>()
                    .OrderByDescending(e => e.OccurredAt)
                    .ThenByDescending(e => e.Id)
                    .Take(200)
                    .ToList(),
                s.State.DebugTimeOffset));
        }

        public Task<int> CatchAsync()
        {
            return ExecuteAsync(s =>
            {
                var hamster = genetics.Catch(s.Now);
                s.Db.Insert(hamster);
                s.Hamsters.Add(hamster);
                s.Log(GameEventType.Catch, $"Пойман хомяк {hamster.Name} (#{hamster.Id}).", hamster.Id);
                return hamster.Id;
            });
        }

        public Task<bool> RenameAsync(int id, string name)
        {
            return ExecuteAsync(s =>
            {
                name = name.Trim();
                if (name.Length == 0 || name.Length > GameRules.MaximumNameLength)
                    throw new InvalidOperationException($"Имя должно содержать от 1 до {GameRules.MaximumNameLength} символов.");
                s.Find(id).Name = name;
                return true;
            });
        }

        public Task<bool> FeedAsync(int id)
        {
            return CareAsync(id, true);
        }

        public Task<bool> WaterAsync(int id)
        {
            return CareAsync(id, false);
        }

        public Task<bool> FeedAndWaterAllAsync()
        {
            return ExecuteAsync(s =>
            {
                foreach (var hamster in s.Hamsters.Where(h => h.IsAlive))
                {
                    ApplyCare(s, hamster, true);
                    ApplyCare(s, hamster, false);
                }

                return true;
            });
        }

        public Task<bool> PlayAsync(int id)
        {
            return ExecuteAsync(s =>
            {
                var hamster = s.FindAlive(id);
                hamster.Happiness = Math.Min(100, hamster.Happiness + GameRules.PlayingHappiness);
                hamster.LastPlayedAt = s.Now;
                s.Log(GameEventType.Playing, $"С {hamster.Name} (#{id}) поиграли.", id);
                return true;
            });
        }

        private Task<bool> CareAsync(int id, bool food)
        {
            return ExecuteAsync(s =>
            {
                var hamster = s.FindAlive(id);
                ApplyCare(s, hamster, food);
                return true;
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

        public Task<bool> DeleteArchivedAsync(int id)
        {
            return ExecuteAsync(s =>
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
                    s.Db.Delete(pregnancy);
                    s.Pregnancies.Remove(pregnancy);
                }

                s.Db.Execute("UPDATE GameEvents SET HamsterId = NULL WHERE HamsterId = ?", id);
                s.Db.Delete(hamster);
                s.Hamsters.Remove(hamster);
                return true;
            });
        }

#if DEBUG
        public Task<bool> MakeAllHappyAsync()
        {
            return ExecuteAsync(s =>
            {
                foreach (var hamster in s.Hamsters.Where(h => h.IsAlive))
                {
                    hamster.Happiness = 100;
                    hamster.LastPlayedAt = s.Now;
                }
                return true;
            });
        }

        public Task<bool> AdvanceAsync(TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero || duration > TimeSpan.FromDays(30))
                throw new ArgumentOutOfRangeException(nameof(duration));
            return ExecuteAsync(_ => true, (long)duration.TotalSeconds);
        }

        public Task<bool> MakeUnhappyAsync(int id)
        {
            return ExecuteAsync(s =>
            {
                s.FindAlive(id).Happiness = 0;
                return true;
            });
        }

        public async Task AdvanceToMidnightAsync()
        {
            var snapshot = await GetSnapshotAsync();
            await AdvanceAsync(NextMidnight(snapshot.Now, clock.TimeZone) - snapshot.Now + TimeSpan.FromSeconds(1));
        }

#endif
        private async Task<T> ExecuteAsync<T>(Func<Simulation, T> action, long advanceSeconds = 0)
        {
            await processingLock.WaitAsync();
            try
            {
                T result = default!;
                await database.RunInTransactionAsync(db =>
                {
                    var state = db.Find<GameState>(GameState.SingleRecordId);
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
                    var simulation = new Simulation(db, state, now, db.Table<Hamster>().ToList(), db.Table<Pregnancy>().ToList());
                    // Existing databases gain this column through CreateTableAsync.
                    // Start the independent happiness clock at their saved simulation time.
                    foreach (var hamster in simulation.Hamsters.Where(h => h.LastPlayedAt == default))
                        hamster.LastPlayedAt = state.LastProcessedAt;

                    // Older active pregnancies did not store the litter size.
                    foreach (var pregnancy in simulation.Pregnancies
                        .Where(p => p.Status == PregnancyStatus.Active && p.LitterSize == 0))
                        pregnancy.LitterSize = RandomLitterSize();

                    Process(simulation);
                    result = action(simulation);
                    foreach (var hamster in simulation.Hamsters)
                        db.Update(hamster);
                    foreach (var pregnancy in simulation.Pregnancies)
                        db.Update(pregnancy);
                    state.LastProcessedAt = now;
                    db.InsertOrReplace(state);
                });
                return result;
            }
            finally
            {
                processingLock.Release();
            }
        }

        private void Process(Simulation s)
        {
            var cursor = s.State.LastProcessedAt;
            var midnight = NextMidnight(cursor, clock.TimeZone);
            while (cursor < s.Now)
            {
                var alive = s.Hamsters.Where(h => h.IsAlive).ToList();
                if (alive.Count == 0 && s.Pregnancies.All(p => p.Status != PregnancyStatus.Active))
                {
                    // Empty pens need no per-period loop, even after years away.
                    SkipBreedingChecks(s.State, s.Now);
                    break;
                }

                var next = s.Now;
                Consider(s.State.NextBreedingCheckAt, ref next);
                Consider(midnight, ref next);
                foreach (var hamster in alive)
                    Consider(DeathAt(hamster), ref next);
                foreach (var pregnancy in s.Pregnancies.Where(p => p.Status == PregnancyStatus.Active))
                    Consider(pregnancy.DueAt, ref next);
                if (next < cursor)
                    next = cursor;
                foreach (var hamster in alive)
                {
                    var loss = HappinessPenalty(hamster, next) - HappinessPenalty(hamster, cursor);
                    hamster.Happiness = Math.Max(0, hamster.Happiness - loss);
                }

                // Equal timestamps: deaths, births, breeding, then Judgment Night.
                foreach (var hamster in alive.Where(h => DeathAt(h) <= next))
                {
                    hamster.IsAlive = false;
                    hamster.Health = 0;
                    s.LogAt(next, GameEventType.Death, $"{hamster.Name} (#{hamster.Id}) умер от голода или жажды.", hamster.Id);
                }

                CancelPregnancies(s);
                foreach (var pregnancy in s.Pregnancies.Where(p => p.Status == PregnancyStatus.Active && p.DueAt <= next).ToList())
                {
                    var mother = s.Find(pregnancy.MotherId);
                    var father = s.Find(pregnancy.FatherId);
                    for (var i = 0; i < pregnancy.LitterSize; i++)
                    {
                        var (child, mutated) = genetics.CreateChild(mother, father, next);
                        s.Db.Insert(child);
                        s.Hamsters.Add(child);
                        s.LogAt(next, GameEventType.Birth,
                            $"Родился {child.Name} (#{child.Id}), поколение {child.Generation}. Родители: #{mother.Id} и #{father.Id}.",
                            child.Id);
                        if (mutated)
                            s.LogAt(next, GameEventType.Mutation,
                                $"У {child.Name} (#{child.Id}) произошла мутация характеристик.", child.Id);
                    }

                    pregnancy.Status = PregnancyStatus.Completed;
                }

                if (s.State.NextBreedingCheckAt <= next)
                {
                    Breed(s, next);
                    s.State.NextBreedingCheckAt += GameRules.BreedingInterval;
                }

                if (midnight <= next)
                {
                    JudgmentNight(s, next);
                    CancelPregnancies(s);
                    midnight = NextMidnight(next, clock.TimeZone);
                }

                cursor = next;
            }
        }

        private static void Consider(DateTimeOffset time, ref DateTimeOffset next)
        {
            if (time < next)
                next = time;
        }

        private static void SkipBreedingChecks(GameState state, DateTimeOffset now)
        {
            if (state.NextBreedingCheckAt > now)
                return;
            var checks = (now - state.NextBreedingCheckAt).Ticks / GameRules.BreedingInterval.Ticks + 1;
            state.NextBreedingCheckAt += TimeSpan.FromTicks(checks * GameRules.BreedingInterval.Ticks);
        }

        private static DateTimeOffset DeathAt(Hamster hamster)
        {
            return (hamster.LastFedAt < hamster.LastWateredAt ? hamster.LastFedAt : hamster.LastWateredAt) + GameRules.SurvivalWithoutCare;
        }

        private static int HappinessPenalty(Hamster hamster, DateTimeOffset at)
        {
            var hoursWithoutPlaying = Math.Max(0, (at - hamster.LastPlayedAt).TotalHours);
            return (int)Math.Min(int.MaxValue, Math.Floor(hoursWithoutPlaying * GameRules.HappinessLossPerHour));
        }

        private static void CancelPregnancies(Simulation s)
        {
            foreach (var pregnancy in s.Pregnancies.Where(p => p.Status == PregnancyStatus.Active))
                if (!s.Find(pregnancy.MotherId).IsAlive)
                    pregnancy.Status = PregnancyStatus.Cancelled;
        }

        private static void Breed(Simulation s, DateTimeOffset at)
        {
            var activePregnancies = s.Pregnancies.Where(p => p.Status == PregnancyStatus.Active).ToList();
            var pregnantMothers = activePregnancies.Select(p => p.MotherId).ToHashSet();
            var males = s.Hamsters.Where(h => h.IsAlive && h.Sex == HamsterSex.Male).ToList();
            var females = s.Hamsters
                .Where(h => h.IsAlive && h.Sex == HamsterSex.Female && !pregnantMothers.Contains(h.Id))
                .ToList();
            if (males.Count == 0 || females.Count == 0)
                return;
            foreach (var mother in females)
            {
                var father = males[Random.Shared.Next(males.Count)];
                var pregnancy = new Pregnancy
                {
                    MotherId = mother.Id,
                    FatherId = father.Id,
                    ConceivedAt = at,
                    DueAt = at + GameRules.PregnancyDuration,
                    LitterSize = RandomLitterSize()
                };
                s.Db.Insert(pregnancy);
                s.Pregnancies.Add(pregnancy);
                s.LogAt(at, GameEventType.Breeding,
                    $"{mother.Name} (#{mother.Id}) ждёт {pregnancy.LitterSize} детёнышей от {father.Name} (#{father.Id}).",
                    mother.Id);
            }
        }

        private static int RandomLitterSize()
        {
            return Random.Shared.Next(GameRules.MinimumLitterSize, GameRules.MaximumLitterSize + 1);
        }

        private void JudgmentNight(Simulation s, DateTimeOffset at)
        {
            var participants = s.Hamsters.Where(h => h.IsAlive).ToList();
            if (participants.Count < 2 || participants.All(h => h.Happiness >= GameRules.UnhappyThreshold))
                return;
            s.LogAt(at, GameEventType.JudgmentNight, $"Началась Судная ночь. Участников: {participants.Count}.");
            while (participants.Count > 1)
            {
                var shuffled = participants.ToArray();
                Random.Shared.Shuffle(shuffled);
                var winners = new List<Hamster>();
                for (var i = 0; i < shuffled.Length; i += 2)
                {
                    if (i + 1 == shuffled.Length)
                    {
                        winners.Add(shuffled[i]);
                        continue;
                    }

                    var (winner, loser) = battles.Fight(shuffled[i], shuffled[i + 1]);
                    winners.Add(winner);
                    s.LogAt(at, GameEventType.Battle, $"{winner.Name} (#{winner.Id}) победил {loser.Name} (#{loser.Id}).", winner.Id);
                    s.LogAt(at, GameEventType.Death, $"{loser.Name} (#{loser.Id}) погиб в Судную ночь.", loser.Id);
                }

                participants = winners;
            }

            s.LogAt(at, GameEventType.JudgmentNight, $"Судная ночь завершена. Выжил {participants[0].Name} (#{participants[0].Id}).", participants[0].Id);
        }

        public static DateTimeOffset NextMidnight(DateTimeOffset after, TimeZoneInfo zone)
        {
            var local = TimeZoneInfo.ConvertTime(after, zone).Date.AddDays(1);
            // Some zones skip midnight during a DST transition. Use their first valid minute.
            while (zone.IsInvalidTime(local))
                local = local.AddMinutes(1);
            var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
            return new DateTimeOffset(local, offset).ToUniversalTime();
        }
    }
}
