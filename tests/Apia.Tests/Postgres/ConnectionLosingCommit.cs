using Apia.Memory.Branch.Commit;
using Npgsql;
using OneOf;

namespace Apia.Tests.Postgres;

/// <summary>Commit that stores a bundle and then throws as if the connection had been lost.</summary>
public sealed class ConnectionLosingCommit(ICommit inner)
    : CommitEnvelope(async staged => await
        inner.Write(staged)
            .Match<Committed, Stale, OneOf<Committed, Stale>>(
                committed => committed.Changes.Count > 2 ? throw new NpgsqlException("The connection was lost.") : committed,
                stale => stale
            )
    );
