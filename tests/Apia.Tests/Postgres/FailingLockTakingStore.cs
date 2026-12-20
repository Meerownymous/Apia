using Apia.Memory.Store;
using Apia.Tests.Entities;
using Marten;
using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>
/// The given store of posts, which at a write takes the advisory lock of the key for the session and then refuses.
/// </summary>
public sealed class FailingLockTakingStore(IDocumentSession session, int lockKey, IStore<Post> inner)
    : StoreEnvelope<Post>(
        inner.Entity,
        inner.Versions,
        inner.All,
        inner.Matching,
        async (_, _, _) =>
        {
            await using (var locking = new NpgsqlCommand($"select pg_advisory_lock({lockKey})", session.Connection))
                await locking.ExecuteNonQueryAsync();
            throw new InvalidOperationException("The store refuses every write.");
        }
    );
