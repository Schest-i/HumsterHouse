using SQLite;

namespace Lab4.MAUI.SQLite.Models
{
    [Table("GameEvents")]
    public class GameEvent
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        // UTC timestamp.
        [Indexed]
        public DateTimeOffset OccurredAt { get; set; }
        public GameEventType Type { get; set; }
        public string Description { get; set; } = string.Empty;

        [Indexed]
        public int? HamsterId { get; set; }
    }
}
