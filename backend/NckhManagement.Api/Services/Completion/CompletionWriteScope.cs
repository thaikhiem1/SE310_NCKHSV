using Microsoft.EntityFrameworkCore.Storage;
using NckhManagement.Api.Services.Files;

namespace NckhManagement.Api.Services.Completion;

internal sealed class CompletionWriteScope(IDbContextTransaction transaction, IFileStorage storage, ILogger logger) : IAsyncDisposable
{
    private readonly List<string> keys = [];
    private bool commitAttempted;
    public void Track(string key) => keys.Add(key);
    public async Task CommitAsync(CancellationToken ct)
    {
        // If the DB connection drops during commit, outcome can be ambiguous. Never delete a potentially committed file.
        commitAttempted = true;
        await transaction.CommitAsync(ct);
    }
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!commitAttempted && keys.Count > 0)
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                try { await transaction.RollbackAsync(timeout.Token); }
                catch (Exception ex) { logger.LogWarning(ex, "Completion rollback unconfirmed; retaining {Count} objects", keys.Count); return; }
                foreach (var key in keys)
                {
                    try { await storage.DeleteAsync(key, timeout.Token); }
                    catch (Exception ex) { logger.LogWarning(ex, "Could not clean uncommitted completion object {Key}", key); }
                }
            }
        }
        finally { await transaction.DisposeAsync(); }
    }
}
