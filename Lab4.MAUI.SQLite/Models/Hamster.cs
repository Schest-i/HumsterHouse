using SQLite;

namespace Lab4.MAUI.SQLite.Models
{
    [Table("Hamsters")]
    public class Hamster
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public HamsterSex Sex { get; set; }
        public int Health { get; set; }
        public int MaxHealth { get; set; }
        public int Strength { get; set; }
        public int Defense { get; set; }
        public int Speed { get; set; }
        public int Happiness { get; set; } = 100;
        // All timestamps in the database use UTC.
        public DateTimeOffset LastFedAt { get; set; }
        public DateTimeOffset LastWateredAt { get; set; }

        public DateTimeOffset LastPlayedAt { get; set; }

        [Indexed]
        public int? MotherId { get; set; }

        [Indexed]
        public int? FatherId { get; set; }
        public int Generation { get; set; }
        public bool IsAlive { get; set; } = true;
        public bool IsReleased { get; set; }

        [Ignore]
        public bool IsActive
        {
            get
            {
                return IsAlive && !IsReleased;
            }
        }
    }
}
