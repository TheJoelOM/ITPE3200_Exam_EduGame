using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EduGameMVC.Repositories;

internal static class RepositoryErrorHandling
{
    public static async Task<T> ReadAsync<T>(
        ILogger logger,
        string repository,
        string operation,
        Func<Task<T>> read)
    {
        try
        {
            return await read();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "[{Repository}] Failed to {Operation}.", repository, operation);
            throw;
        }
    }

    public static async Task<bool> WriteAsync(
        ILogger logger,
        string repository,
        string operation,
        Func<Task> write)
    {
        try
        {
            await write();
            return true;
        }
        catch (Exception exception) when (exception is DbUpdateException or SqliteException)
        {
            logger.LogError(exception, "[{Repository}] Failed to {Operation}.", repository, operation);
            return false;
        }
    }
}
