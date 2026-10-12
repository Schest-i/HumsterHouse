namespace Lab4.MAUI.SQLite.Configuration
{
    public static class GameRules
    {
        public static readonly TimeSpan BreedingInterval = TimeSpan.FromHours(6);
        public static readonly TimeSpan PregnancyDuration = TimeSpan.FromHours(2);
        public static readonly TimeSpan SurvivalWithoutCare = TimeSpan.FromHours(32);
        public const int UnhappyThreshold = 30;
        public const int HappinessLossPerHour = 4;
        public const int PlayingHappiness = 30;
        public const double MutationChance = 0.15;
        public const int MinimumLitterSize = 1;
        public const int MaximumLitterSize = 2;
        public const int MaximumStat = 1000;
        public const int MaximumNameLength = 40;
    }
}
