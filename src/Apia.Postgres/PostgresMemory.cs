using System.Collections.Concurrent;
using System.Reflection;
using Apia.Blobs;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>A memory in Postgres, kept through a Marten store.</summary>
/// <remarks>
/// Composed from a connection string it brings its own settings and a connection pool of its own. Composed from a
/// document store it keeps that store's settings, whose id members agree with the blueprints, and the guard sets how
/// many commits run at once. Reads see committed state and run outside the guard. A commit is one transaction. A type
/// the given stores hold is kept in theirs. A type whose blueprint names a <see cref="BlobFeature"/> keeps blobs.
/// </remarks>
public sealed class PostgresMemory : MemoryEnvelope
{
    /// <summary>The connections of the pool at most, where the connection string names no number.</summary>
    private const int DEFAULT_POOL_SIZE = 20;

    /// <summary>The statements a connection keeps prepared, where the connection string names no number.</summary>
    private const int DEFAULT_PREPARED_STATEMENTS = 32;

    /// <summary>
    /// A memory of these types in the database at the connection string, in Marten's default schema, which it
    /// creates and updates as Marten does.
    /// </summary>
    public PostgresMemory(string connection, params IBlueprints[] types)
        : this(connection, "public", types)
    {
    }

    /// <summary>The memory of the connection string and the types, keeping its tables in the given schema.</summary>
    public PostgresMemory(string connection, string schema, params IBlueprints[] types)
        : this(connection, schema, new EmptyWarps(), types)
    {
    }

    /// <summary>The memory of the connection string in the given schema, with the warps for its queries.</summary>
    public PostgresMemory(string connection, string schema, IWarps warps, params IBlueprints[] types)
        : base(
            new BlueprintMemory(
                warps,
                identities =>
                    Plain(
                        Settings(connection),
                        schema,
                        identities,
                        new ConcurrentDictionary<Type, MemberInfo>()
                    ),
                types
            )
        )
    {
    }

    /// <summary>A memory over the Marten store, each type in a document table of its own.</summary>
    public PostgresMemory(IDocumentStore store, IWarps warps, IGuard commits, params IBlueprints[] types)
        : this(store, warps, commits, new EmptyTargetedStores<IDocumentSession>(), types)
    {
    }

    /// <summary>
    /// A memory over the Marten store, in which the given stores keep their types, each made for a session and
    /// queueing its writes there as Store, Delete and QueueSqlCommand do.
    /// </summary>
    public PostgresMemory(
        IDocumentStore store,
        IWarps warps,
        IGuard commits,
        ITargetedStores<IDocumentSession> stores,
        params IBlueprints[] types
    )
        : base(
            new BlueprintMemory(
                warps,
                identities => Plain(store, identities, commits, stores),
                types
            )
        )
    {
    }

    /// <summary>The connection string with a bounded pool and prepared statements, wherever it names neither.</summary>
    private static NpgsqlConnectionStringBuilder Settings(string connection)
    {
        var settings = new NpgsqlConnectionStringBuilder(connection);
        if (!settings.ShouldSerialize("Maximum Pool Size"))
            settings.MaxPoolSize = Math.Max(DEFAULT_POOL_SIZE, settings.MinPoolSize);
        if (!settings.ShouldSerialize("Max Auto Prepare"))
            settings.MaxAutoPrepare = DEFAULT_PREPARED_STATEMENTS;
        return settings;
    }

    /// <summary>
    /// A Marten store over the schema, which keeps the documents of a type under the member noted for it by the time
    /// Marten first lays the type out.
    /// </summary>
    private static IDocumentStore Documents(string connection, string schema, IDictionary<Type, MemberInfo> members) =>
        DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = schema;
            options.Policies.ForAllDocuments(mapping =>
            {
                if (members.TryGetValue(mapping.DocumentType, out var member))
                    mapping.IdMember = member;
            });
        });

    /// <summary>
    /// The memory over a Marten store of its own in the schema, without features and warps, its commits as wide as
    /// the pool of the settings, each type's documents kept under the member noted for it.
    /// </summary>
    private static IMemory Plain(
        NpgsqlConnectionStringBuilder settings,
        string schema,
        IIdentities identities,
        IDictionary<Type, MemberInfo> members
    ) =>
        Plain(
            Documents(settings.ConnectionString, schema, members),
            new MemberVerifyingIdentities(identities),
            new ProcessGuard(
                new SemaphoreSlim(settings.MaxPoolSize, settings.MaxPoolSize)
            ),
            new IdMemberNotingTargetedStores(
                identities,
                members,
                new EmptyTargetedStores<IDocumentSession>()
            )
        );

    /// <summary>The memory over the Marten store without features and warps, its commits passing the given guard.</summary>
    private static IMemory Plain(
        IDocumentStore store,
        IIdentities identities,
        IGuard commits,
        ITargetedStores<IDocumentSession> specialised
    )
    {
        var stores = new SessionOpeningStores(store, identities, specialised);
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(stores)
            ),
            new StoreBranches(
                stores,
                identities,
                new AnswerConfirmingCommit(
                    stores,
                    new RetryingCommit(
                        stores,
                        new TurnTakingCommit(
                            commits,
                            new PostgresCommit(store, identities, specialised)
                        )
                    )
                )
            )
        );
    }
}
