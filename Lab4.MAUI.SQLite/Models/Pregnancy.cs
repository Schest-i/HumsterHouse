using SQLite;

namespace Lab4.MAUI.SQLite.Models
{
    [Table("Pregnancies")]
    public class Pregnancy
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int MotherId { get; set; }

        [Indexed]
        public int FatherId { get; set; }
        // UTC timestamps.
        public DateTimeOffset ConceivedAt { get; set; }
        public DateTimeOffset DueAt { get; set; }
        public int LitterSize { get; set; }

        public PregnancyStatus Status { get; set; } = PregnancyStatus.Active;
    }
}
