using SQLite;

namespace Lab4.MAUI.SQLite.Data
{
    public static class DatabaseSettings
    {
        public const string DatabaseFilename = "Hamsterocalypse.db3";
        public const SQLiteOpenFlags Flags = SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache;
        public static string DatabasePath
        {
            get
            {
                return Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename);
            }
        }
    }
}
