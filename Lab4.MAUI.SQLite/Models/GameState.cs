using SQLite;

namespace Lab4.MAUI.SQLite.Models
{
    [Table("GameState")]
    public class GameState
    {
        public const int SingleRecordId = 1;
        [PrimaryKey]
        public int Id { get; set; } = SingleRecordId;
        // UTC timestamps, initialized by the game engine using its clock.
        public DateTimeOffset LastProcessedAt { get; set; }
        public DateTimeOffset NextBreedingCheckAt { get; set; }
        // Virtual time offset in seconds.
        public long DebugTimeOffset { get; set; }
    }
}
