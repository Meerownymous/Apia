using Apia.Memory.Branch.Commit;
using Npgsql;
using OneOf;

namespace Apia.Tests.Postgres;

/// <summary>The given commit, which stores a bundle and then throws as if the connection was lost.</summary>
public sealed class ConnectionLosingCommit(ICommit inner)
    : CommitEnvelope(async staged => await
        inner.Write(staged)
            .Match<Committed, Stale, OneOf<Committed, Stale>>(
                // A write of only one member saves a post and renews a revision, which are two changes.
                committed => committed.Changes.Count > 2 ? throw new NpgsqlException("The connection was lost.") : committed,
                stale => stale
            )
    );
