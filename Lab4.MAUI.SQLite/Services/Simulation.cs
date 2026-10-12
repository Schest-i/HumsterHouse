using Lab4.MAUI.SQLite.Data;
using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.Services
{
    internal sealed class Simulation
    {
        public AppDatabase Database { get; }
        public GameState State { get; }
        public DateTimeOffset Now { get; }
        public List<Hamster> Hamsters { get; }
        public List<Pregnancy> Pregnancies { get; }
        public List<GameEvent> Events { get; } = [];

        public Simulation(AppDatabase database, GameState state, DateTimeOffset now,
            List<Hamster> hamsters, List<Pregnancy> pregnancies)
        {
            Database = database;
            State = state;
            Now = now;
            Hamsters = hamsters;
            Pregnancies = pregnancies;
        }

        public Hamster Find(int id)
        {
            return Hamsters.FirstOrDefault(h => h.Id == id) ?? throw new InvalidOperationException("Хомяк больше не существует.");
        }

        public Hamster FindAlive(int id)
        {
            var hamster = Find(id);
            if (!hamster.IsActive)
                throw new InvalidOperationException("Этот хомяк больше не находится в загоне.");
            return hamster;
        }

        public void Log(GameEventType type, string description, int? id = null)
        {
            LogAt(Now, type, description, id);
        }

        public void LogAt(DateTimeOffset at, GameEventType type, string description, int? id = null)
        {
            Events.Add(new GameEvent
            {
                OccurredAt = at,
                Type = type,
                Description = description,
                HamsterId = id
            });
        }
    }
}
