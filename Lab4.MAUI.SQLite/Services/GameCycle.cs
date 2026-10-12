using Lab4.MAUI.SQLite.Configuration;
using Lab4.MAUI.SQLite.Models;
using Lab4.MAUI.SQLite.Services.Time;

namespace Lab4.MAUI.SQLite.Services
{
    public sealed class GameCycle
    {
        private readonly IGameClock clock;
        private readonly GeneticsService genetics;
        private readonly BattleService battles;

        public GameCycle(IGameClock clock, GeneticsService genetics, BattleService battles)
        {
            this.clock = clock;
            this.genetics = genetics;
            this.battles = battles;
        }

        private static void InitializeExistingData(Simulation simulation)
        {
            foreach (var hamster in simulation.Hamsters.Where(h => h.LastPlayedAt == default))
                hamster.LastPlayedAt = simulation.State.LastProcessedAt;
            foreach (var pregnancy in simulation.Pregnancies
                .Where(p => p.Status == PregnancyStatus.Active && p.LitterSize == 0))
                pregnancy.LitterSize = RandomLitterSize();
        }

        internal async Task ProcessAsync(Simulation s)
        {
            InitializeExistingData(s);
            var cursor = s.State.LastProcessedAt;
            var midnight = NextMidnight(cursor);
            while (cursor < s.Now)
            {
                var alive = s.Hamsters.Where(h => h.IsActive).ToList();
                if (alive.Count == 0 && s.Pregnancies.All(p => p.Status != PregnancyStatus.Active))
                {
                    SkipBreedingChecks(s.State, s.Now);
                    break;
                }

                var next = FindNextEvent(s, alive, cursor, midnight);
                UpdateHappiness(alive, cursor, next);

                // Equal timestamps: deaths, births, breeding, then Judgment Night.
                ProcessDeaths(s, alive, next);
                CancelPregnancies(s);
                await ProcessBirthsAsync(s, next);

                if (s.State.NextBreedingCheckAt <= next)
                {
                    await BreedAsync(s, next);
                    s.State.NextBreedingCheckAt += GameRules.BreedingInterval;
                }

                if (midnight <= next)
                {
                    JudgmentNight(s, next);
                    CancelPregnancies(s);
                    midnight = NextMidnight(next);
                }

                cursor = next;
            }
        }

        private static DateTimeOffset FindNextEvent(Simulation s, List<Hamster> alive,
            DateTimeOffset cursor, DateTimeOffset midnight)
        {
            var next = Earlier(s.Now, s.State.NextBreedingCheckAt);
            next = Earlier(next, midnight);
            foreach (var hamster in alive)
                next = Earlier(next, DeathAt(hamster));
            foreach (var pregnancy in s.Pregnancies.Where(p => p.Status == PregnancyStatus.Active))
                next = Earlier(next, pregnancy.DueAt);
            return next < cursor ? cursor : next;
        }

        private static DateTimeOffset Earlier(DateTimeOffset first, DateTimeOffset second)
        {
            return first < second ? first : second;
        }

        private static void UpdateHappiness(List<Hamster> alive, DateTimeOffset from, DateTimeOffset to)
        {
            foreach (var hamster in alive)
            {
                var loss = HappinessPenalty(hamster, to) - HappinessPenalty(hamster, from);
                hamster.Happiness = Math.Max(0, hamster.Happiness - loss);
            }
        }

        private static void ProcessDeaths(Simulation s, List<Hamster> alive, DateTimeOffset at)
        {
            foreach (var hamster in alive.Where(h => DeathAt(h) <= at))
            {
                hamster.IsAlive = false;
                hamster.Health = 0;
                s.LogAt(at, GameEventType.Death, $"{hamster.Name} (#{hamster.Id}) умер от голода или жажды.", hamster.Id);
            }
        }

        private async Task ProcessBirthsAsync(Simulation s, DateTimeOffset at)
        {
            var children = new List<Hamster>();
            var mutatedChildren = new HashSet<Hamster>();
            foreach (var pregnancy in s.Pregnancies.Where(p => p.Status == PregnancyStatus.Active && p.DueAt <= at))
            {
                var mother = s.Find(pregnancy.MotherId);
                var father = s.Find(pregnancy.FatherId);
                for (var i = 0; i < pregnancy.LitterSize; i++)
                {
                    var (child, mutated) = genetics.CreateChild(mother, father, at);
                    children.Add(child);
                    if (mutated)
                        mutatedChildren.Add(child);
                }
                pregnancy.Status = PregnancyStatus.Completed;
            }

            await s.Database.InsertHamstersAsync(children);
            s.Hamsters.AddRange(children);
            foreach (var child in children)
            {
                s.LogAt(at, GameEventType.Birth,
                    $"Родился {child.Name} (#{child.Id}), поколение {child.Generation}. Родители: #{child.MotherId} и #{child.FatherId}.", child.Id);
                if (mutatedChildren.Contains(child))
                    s.LogAt(at, GameEventType.Mutation,
                        $"У {child.Name} (#{child.Id}) произошла мутация характеристик.", child.Id);
            }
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
                if (!s.Find(pregnancy.MotherId).IsActive)
                    pregnancy.Status = PregnancyStatus.Cancelled;
        }

        private static async Task BreedAsync(Simulation s, DateTimeOffset at)
        {
            var activePregnancies = s.Pregnancies.Where(p => p.Status == PregnancyStatus.Active).ToList();
            var pregnantMothers = activePregnancies.Select(p => p.MotherId).ToHashSet();
            var males = s.Hamsters.Where(h => h.IsActive && h.Sex == HamsterSex.Male).ToList();
            var females = s.Hamsters
                .Where(h => h.IsActive && h.Sex == HamsterSex.Female && !pregnantMothers.Contains(h.Id))
                .ToList();
            if (males.Count == 0 || females.Count == 0)
                return;
            var pregnancies = new List<Pregnancy>();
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
                pregnancies.Add(pregnancy);
                s.LogAt(at, GameEventType.Breeding,
                    $"{mother.Name} (#{mother.Id}) ждёт {pregnancy.LitterSize} детёнышей от {father.Name} (#{father.Id}).",
                    mother.Id);
            }
            await s.Database.InsertPregnanciesAsync(pregnancies);
            s.Pregnancies.AddRange(pregnancies);
        }

        private static int RandomLitterSize()
        {
            return Random.Shared.Next(GameRules.MinimumLitterSize, GameRules.MaximumLitterSize + 1);
        }

        private void JudgmentNight(Simulation s, DateTimeOffset at)
        {
            var participants = s.Hamsters.Where(h => h.IsActive).ToList();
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

        public DateTimeOffset NextMidnight(DateTimeOffset after)
        {
            var zone = clock.TimeZone;
            var local = TimeZoneInfo.ConvertTime(after, zone).Date.AddDays(1);
            // Some zones skip midnight during a DST transition. Use their first valid minute.
            while (zone.IsInvalidTime(local))
                local = local.AddMinutes(1);
            var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
            return new DateTimeOffset(local, offset).ToUniversalTime();
        }
    }
}
