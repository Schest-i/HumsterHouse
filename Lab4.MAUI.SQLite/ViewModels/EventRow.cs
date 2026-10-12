using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.ViewModels
{
    public sealed class EventRow
    {
        private readonly GameEvent gameEvent;
        public EventRow(GameEvent gameEvent)
        {
            this.gameEvent = gameEvent;
        }

        public string Time
        {
            get
            {
                return gameEvent.OccurredAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");
            }
        }

        public string Description
        {
            get
            {
                return gameEvent.Description;
            }
        }
    }
}
