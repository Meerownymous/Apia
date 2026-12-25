using Apia.Memory;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Identity;

namespace Apia.Tests.Postgres;

/// <summary>
/// A memory of users with a pool of four connections, whose commits wait for their turn at the given guard.
/// </summary>
public sealed class GuardedUserMemory(string connection, string schema, IGuard commits)
    : MemoryEnvelope(() =>
        new DeterminismVerifyingMemory(
            new PostgresMemory(
                new ExampleDocumentStore($"{connection};Maximum Pool Size=4", schema),
                new EmptyWarps(),
                commits,
                new ExampleBlueprint()
            )
        )
    );
