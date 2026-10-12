using SQLite;
using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.Data
{
    public class AppDatabase
    {
        private readonly SemaphoreSlim initializationLock = new(1, 1);
        private SQLiteAsyncConnection? database;
        // Lazy initialization, as in the manual. Concurrent first requests
        // must wait until every table has been created successfully.
        private async Task<SQLiteAsyncConnection> GetDatabaseAsync()
        {
            await initializationLock.WaitAsync();
            try
            {
                if (database is not null)
                    return database;
                var connection = new SQLiteAsyncConnection(DatabaseSettings.DatabasePath, DatabaseSettings.Flags, storeDateTimeAsTicks: true);
                try
                {
                    await connection.CreateTableAsync<Hamster>();
                    await connection.CreateTableAsync<Pregnancy>();
                    await connection.CreateTableAsync<GameEvent>();
                    await connection.CreateTableAsync<GameState>();
                }
                catch
                {
                    await connection.CloseAsync();
                    throw;
                }

                database = connection;
                return connection;
            }
            finally
            {
                initializationLock.Release();
            }
        }

        public async Task<List<Hamster>> GetHamstersAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Hamster>().OrderBy(h => h.Id).ToListAsync();
        }

        public async Task<List<Hamster>> GetAliveHamstersAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Hamster>().Where(h => h.IsAlive).OrderBy(h => h.Id).ToListAsync();
        }

        public async Task<List<Hamster>> GetDeadHamstersAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Hamster>().Where(h => !h.IsAlive).OrderBy(h => h.Id).ToListAsync();
        }

        public Task<Hamster?> GetHamsterAsync(int id)
        {
            return FindAsync<Hamster>(id);
        }

        public Task<int> SaveHamsterAsync(Hamster hamster)
        {
            return SaveAsync(hamster, hamster.Id);
        }

        // Physical deletion for the archive. For a death, save IsAlive = false.
        public Task<int> DeleteHamsterAsync(Hamster hamster)
        {
            return DeleteAsync(hamster);
        }

        public async Task<List<Pregnancy>> GetPregnanciesAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Pregnancy>().OrderBy(p => p.DueAt).ToListAsync();
        }

        public async Task<List<Pregnancy>> GetActivePregnanciesAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Pregnancy>().Where(p => p.Status == PregnancyStatus.Active).OrderBy(p => p.DueAt).ToListAsync();
        }

        public Task<Pregnancy?> GetPregnancyAsync(int id)
        {
            return FindAsync<Pregnancy>(id);
        }

        public Task<int> SavePregnancyAsync(Pregnancy pregnancy)
        {
            return SaveAsync(pregnancy, pregnancy.Id);
        }

        public Task<int> DeletePregnancyAsync(Pregnancy pregnancy)
        {
            return DeleteAsync(pregnancy);
        }

        public async Task<List<GameEvent>> GetEventsAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<GameEvent>().OrderByDescending(e => e.OccurredAt).ThenByDescending(e => e.Id).ToListAsync();
        }

        public Task<GameEvent?> GetEventAsync(int id)
        {
            return FindAsync<GameEvent>(id);
        }

        public Task<int> SaveEventAsync(GameEvent gameEvent)
        {
            return SaveAsync(gameEvent, gameEvent.Id);
        }

        public Task<int> DeleteEventAsync(GameEvent gameEvent)
        {
            return DeleteAsync(gameEvent);
        }

        public Task<GameState?> GetGameStateAsync()
        {
            return FindAsync<GameState>(GameState.SingleRecordId);
        }

        public async Task<int> SaveGameStateAsync(GameState state)
        {
            if (state.Id != GameState.SingleRecordId)
                throw new ArgumentException("GameState must have Id = 1.", nameof(state));
            var db = await GetDatabaseAsync();
            return await db.InsertOrReplaceAsync(state);
        }

        public async Task<int> DeleteGameStateAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.DeleteAsync<GameState>(GameState.SingleRecordId);
        }

        private async Task<T?> FindAsync<T>(int id)
            where T : class, new()
        {
            var db = await GetDatabaseAsync();
            return await db.FindAsync<T>(id);
        }

        // Id = 0 means a new record; SQLite assigns its auto-incremented Id.
        private async Task<int> SaveAsync(object item, int id)
        {
            var db = await GetDatabaseAsync();
            return id == 0 ? await db.InsertAsync(item) : await db.UpdateAsync(item);
        }

        private async Task<int> DeleteAsync(object item)
        {
            var db = await GetDatabaseAsync();
            return await db.DeleteAsync(item);
        }

        // The future engine can save hamsters, births, events and its timestamp
        // atomically. Use the supplied connection; the callback must be synchronous.
        public async Task RunInTransactionAsync(Action<SQLiteConnection> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            var db = await GetDatabaseAsync();
            await db.RunInTransactionAsync(action);
        }
    }
}
