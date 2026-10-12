using Lab4.MAUI.SQLite.Configuration;
using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.ViewModels
{
    public sealed class HamsterRow
    {
        private readonly Hamster hamster;
        private readonly DateTimeOffset now;
        private readonly Pregnancy? pregnancy;
        public HamsterRow(Hamster hamster, DateTimeOffset now, Pregnancy? pregnancy)
        {
            this.hamster = hamster;
            this.now = now;
            this.pregnancy = pregnancy;
        }

        public int Id
        {
            get
            {
                return hamster.Id;
            }
        }

        public string Name
        {
            get
            {
                return hamster.Name;
            }
        }

        public string Identity
        {
            get
            {
                return $"#{hamster.Id} · {(hamster.Sex == HamsterSex.Male ? "Самец" : "Самка")} · Поколение {hamster.Generation}";
            }
        }

        public string Stats
        {
            get
            {
                return $"Здоровье {hamster.Health}/{hamster.MaxHealth} · Сила {hamster.Strength} · Защита {hamster.Defense} · Скорость {hamster.Speed}";
            }
        }

        public string Mood
        {
            get
            {
                return hamster.IsAlive ? $"Счастье: {hamster.Happiness}/100{(hamster.Happiness < GameRules.UnhappyThreshold ? " · Несчастен" : "")}" : "В архиве";
            }
        }

        public double Happiness
        {
            get
            {
                return hamster.Happiness / 100.0;
            }
        }

        public string Care
        {
            get
            {
                return hamster.IsAlive ? $"Еда: {Remaining(hamster.LastFedAt)} · Вода: {Remaining(hamster.LastWateredAt)}" : "Хомяк умер";
            }
        }

        public string Pregnancy
        {
            get
            {
                return pregnancy is null ? string.Empty :
                    $"Ожидается {pregnancy.LitterSize} детёнышей · Рождение через {Duration(pregnancy.DueAt - now)}";
            }
        }

        public string Parents
        {
            get
            {
                return $"Мать: {Parent(hamster.MotherId)} · Отец: {Parent(hamster.FatherId)}";
            }
        }

        public bool IsAlive
        {
            get
            {
                return hamster.IsAlive;
            }
        }

        private string Remaining(DateTimeOffset lastCare)
        {
            return Duration(lastCare + GameRules.SurvivalWithoutCare - now);
        }

        private static string Parent(int? id)
        {
            return id.HasValue ? $"#{id.Value}" : "—";
        }

        private static string Duration(TimeSpan time)
        {
            var minutes = Math.Max(0, (int)Math.Ceiling(time.TotalMinutes));
            return $"{minutes / 60} ч {minutes % 60} мин";
        }
    }
}
