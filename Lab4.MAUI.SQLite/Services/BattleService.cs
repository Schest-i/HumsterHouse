using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.Services
{
    public sealed class BattleService
    {
        public (Hamster Winner, Hamster Loser) Fight(Hamster first, Hamster second)
        {
            var attacker = first.Speed > second.Speed || (first.Speed == second.Speed && Random.Shared.Next(2) == 0) ? first : second;
            var defender = attacker == first ? second : first;
            // At least one point of damage per turn guarantees that every fight ends.
            while (attacker.Health > 0 && defender.Health > 0)
            {
                defender.Health = Math.Max(0, defender.Health - Math.Max(1, attacker.Strength + Random.Shared.Next(0, 3) - defender.Defense));
                if (defender.Health == 0)
                    break;
                (attacker, defender) = (defender, attacker);
            }

            defender.IsAlive = false;
            attacker.Health = attacker.MaxHealth;
            return (attacker, defender);
        }
    }
}
