namespace Lab4.MAUI.SQLite.Services.Time
{
    public sealed class GameClock : IGameClock
    {
        public DateTimeOffset UtcNow
        {
            get
            {
                return DateTimeOffset.UtcNow;
            }
        }

        public TimeZoneInfo TimeZone
        {
            get
            {
                return TimeZoneInfo.Local;
            }
        }
    }
}
