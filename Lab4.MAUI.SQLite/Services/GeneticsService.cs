using Lab4.MAUI.SQLite.Services.Names;
using Lab4.MAUI.SQLite.Configuration;
using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.Services
{
    public sealed class GeneticsService
    {
        public Hamster Catch(DateTimeOffset now)
        {
            var sex = Random.Shared.Next(2) == 0 ? HamsterSex.Male : HamsterSex.Female;
            var hamster = new Hamster
            {
                Name = HamsterNameCatalog.GetRandomName(sex),
                Sex = sex,
                MaxHealth = Random.Shared.Next(20, 31),
                Strength = Random.Shared.Next(3, 8),
                Defense = Random.Shared.Next(1, 5),
                Speed = Random.Shared.Next(1, 8),
                LastFedAt = now,
                LastWateredAt = now,
                LastPlayedAt = now
            };
            hamster.Health = hamster.MaxHealth;
            return hamster;
        }

        public (Hamster Child, bool Mutated) CreateChild(Hamster mother, Hamster father, DateTimeOffset now)
        {
            var mutated = false;
            var sex = Random.Shared.Next(2) == 0 ? HamsterSex.Male : HamsterSex.Female;
            var child = new Hamster
            {
                Name = HamsterNameCatalog.GetRandomName(sex),
                Sex = sex,
                MaxHealth = Inherit(mother.MaxHealth, father.MaxHealth, ref mutated),
                Strength = Inherit(mother.Strength, father.Strength, ref mutated),
                Defense = Inherit(mother.Defense, father.Defense, ref mutated),
                Speed = Inherit(mother.Speed, father.Speed, ref mutated),
                MotherId = mother.Id,
                FatherId = father.Id,
                Generation = Math.Max(mother.Generation, father.Generation) + 1,
                LastFedAt = now,
                LastWateredAt = now,
                LastPlayedAt = now
            };
            child.Health = child.MaxHealth;
            return (child, mutated);
        }

        private static int Inherit(int maternal, int paternal, ref bool mutated)
        {
            var value = Random.Shared.Next(Math.Min(maternal, paternal), Math.Max(maternal, paternal) + 1);
            if (Random.Shared.NextDouble() < GameRules.MutationChance)
            {
                value += Random.Shared.Next(2) == 0 ? -2 : 3;
                mutated = true;
            }

            return Math.Clamp(value, 1, GameRules.MaximumStat);
        }
    }
}
