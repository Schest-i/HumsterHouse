using SQLite;
using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.Services
{
    public sealed class GameSnapshot
    {
        public DateTimeOffset Now { get; }
        public List<Hamster> Hamsters { get; }
        public List<Pregnancy> Pregnancies { get; }
        public List<GameEvent> Events { get; }
        public long DebugTimeOffset { get; }

        public GameSnapshot(DateTimeOffset now, List<Hamster> hamsters, List<Pregnancy> pregnancies,
            List<GameEvent> events, long debugTimeOffset)
        {
            Now = now;
            Hamsters = hamsters;
            Pregnancies = pregnancies;
            Events = events;
            DebugTimeOffset = debugTimeOffset;
        }
    }
}
