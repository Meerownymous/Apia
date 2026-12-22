using Apia.Memory.Branch.Commit;
using Npgsql;
using OneOf;

namespace Apia.Tests.Postgres;

/// <summary>The given commit, which loses its connection once a write of several members is stored.</summary>
public sealed class ConnectionLosingCommit(ICommit inner)
    : CommitEnvelope(async staged => await
        inner.Write(staged)
            .Match<Committed, Stale, OneOf<Committed, Stale>>(
                // A write of one member saves a post and renews a revision.
                committed => committed.Changes.Count > 2 ? throw new NpgsqlException("The connection was lost.") : committed,
                stale => stale
            )
    );
