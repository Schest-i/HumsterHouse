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

        public async Task<int> SaveHamsterAsync(Hamster hamster)
        {
            var db = await GetDatabaseAsync();
            return hamster.Id == 0 ? await db.InsertAsync(hamster) : await db.UpdateAsync(hamster);
        }

        public async Task<int> DeleteHamsterAsync(Hamster hamster)
        {
            var db = await GetDatabaseAsync();
            return await db.DeleteAsync(hamster);
        }

        public async Task<List<Pregnancy>> GetPregnanciesAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Pregnancy>().OrderBy(p => p.DueAt).ToListAsync();
        }

        public async Task<int> SavePregnancyAsync(Pregnancy pregnancy)
        {
            var db = await GetDatabaseAsync();
            return pregnancy.Id == 0 ? await db.InsertAsync(pregnancy) : await db.UpdateAsync(pregnancy);
        }

        public async Task<int> DeletePregnancyAsync(Pregnancy pregnancy)
        {
            var db = await GetDatabaseAsync();
            return await db.DeleteAsync(pregnancy);
        }

        public async Task<List<GameEvent>> GetEventsAsync(int limit = 200)
        {
            var db = await GetDatabaseAsync();
            return await db.Table<GameEvent>()
                .OrderByDescending(e => e.OccurredAt)
                .ThenByDescending(e => e.Id)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<int> SaveEventAsync(GameEvent gameEvent)
        {
            var db = await GetDatabaseAsync();
            return gameEvent.Id == 0 ? await db.InsertAsync(gameEvent) : await db.UpdateAsync(gameEvent);
        }

        public async Task ClearHamsterEventReferencesAsync(int hamsterId)
        {
            var db = await GetDatabaseAsync();
            await db.ExecuteAsync("UPDATE GameEvents SET HamsterId = NULL WHERE HamsterId = ?", hamsterId);
        }

        public async Task<GameState?> GetGameStateAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.FindAsync<GameState>(GameState.SingleRecordId);
        }

        public async Task<int> SaveGameStateAsync(GameState state)
        {
            if (state.Id != GameState.SingleRecordId)
                throw new ArgumentException("GameState must have Id = 1.", nameof(state));
            var db = await GetDatabaseAsync();
            return await db.InsertOrReplaceAsync(state);
        }

        // GameEngine serializes operations. Await the whole action before committing.
        public async Task RunInTransactionAsync(Func<Task> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            var db = await GetDatabaseAsync();
            await db.ExecuteAsync("BEGIN IMMEDIATE TRANSACTION");
            try
            {
                await action();
                await db.ExecuteAsync("COMMIT");
            }
            catch
            {
                await db.ExecuteAsync("ROLLBACK");
                throw;
            }
        }
    }
}
