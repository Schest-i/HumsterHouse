namespace Lab4.MAUI.SQLite.Services.Time
{
    public interface IGameClock
    {
        DateTimeOffset UtcNow { get; }

        TimeZoneInfo TimeZone { get; }
    }
}
