using System.Linq.Expressions;
using Apia.Composition;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Query;
using Marten;
using Npgsql;

namespace Apia.Postgres;

/// <summary>
/// A memory keeping its entities in Postgres through a Marten store, for production and several instances over
/// one database.
/// </summary>
/// <remarks>
/// Composed from a connection string it brings its own settings; make one per process, since each has a
/// connection pool of its own. Composed from a document store, configure that store so that its id members agree
/// with the identities; the guard then sets how many commits run at once: as wide as the connection pool carries,
/// narrower where commits of one entity type race. Reads see committed state and run outside the guard. One
/// entity type takes a specialised store at composition, the seam that replaces it without touching a use case;
/// the memory keeps one transaction per commit, the session's, and every store writes through it.
/// </remarks>
public sealed class PostgresMemory : IMemory
{
    /// <summary>The connections a memory's pool holds at most, where the connection string names no number.</summary>
    private const int Pool = 20;

    /// <summary>The statements a connection keeps prepared, where the connection string names no number.</summary>
    private const int Prepared = 32;

    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>
    /// A memory of the identified types in the database at the connection string, in Marten's default schema, which
    /// it creates and updates as Marten does.
    /// </summary>
    public PostgresMemory(string connection, params IIdentities[] identities)
        : this(connection, "public", identities)
    {
    }

    /// <summary>The memory of the connection string and the identities, keeping its tables in the given schema.</summary>
    public PostgresMemory(string connection, string schema, params IIdentities[] identities)
        : this(
            Settings(connection),
            schema,
            new JoinedIdentities(identities),
            new EmptyWarps()
        )
    {
    }

    /// <summary>The memory of the connection string in the given schema, with the warps for its queries.</summary>
    public PostgresMemory(string connection, string schema, IIdentities identities, IWarps warps)
        : this(
            Settings(connection),
            schema,
            identities,
            warps
        )
    {
    }

    /// <summary>A memory in which every entity type keeps the Marten document table Postgres gives it.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IGuard commits
    )
        : this(store, identities, warps, commits, new EmptyStores<IDocumentSession>())
    {
    }

    /// <summary>A memory in which the given types keep a specialised store, made in every session the memory opens and queueing its writes there, as Store, Delete and QueueSqlCommand do, so they go out with the commit.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IGuard commits,
        IStoresIn<IDocumentSession> stores
    )
    {
        recall = new ComposedRecall(
            new PostgresVaults(store, identities, stores),
            warps
        );
        branches = new PostgresBranches(store, identities, warps, commits, stores);
    }

    private PostgresMemory(
        NpgsqlConnectionStringBuilder settings, string schema, IIdentities identities, IWarps warps
    )
        : this(
            Documents(settings.ConnectionString, schema, identities),
            new IdentitiesByMember(identities),
            warps,
            new ProcessGuard(
                new SemaphoreSlim(settings.MaxPoolSize, settings.MaxPoolSize)
            )
        )
    {
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;

    /// <summary>The connection string with a bounded pool and prepared statements, wherever it names neither.</summary>
    private static NpgsqlConnectionStringBuilder Settings(string connection)
    {
        var settings = new NpgsqlConnectionStringBuilder(connection);
        if (!settings.ShouldSerialize("Maximum Pool Size"))
            settings.MaxPoolSize = Math.Max(Pool, settings.MinPoolSize);
        if (!settings.ShouldSerialize("Max Auto Prepare"))
            settings.MaxAutoPrepare = Prepared;
        return settings;
    }

    /// <summary>A Marten store keeping each identified type's id in the member its identity names.</summary>
    private static IDocumentStore Documents(string connection, string schema, IIdentities identities) =>
        DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = schema;
            identities.NoteIdMembers(
                new MartenDocumentIds(options)
            );
        });

    // Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
    /// <summary>The document ids of a Marten store being configured, set to each member noted.</summary>
    private sealed class MartenDocumentIds(StoreOptions options) : IIdMembers
    {
        public void Note<T>(Expression<Func<T, Guid>> member) =>
            options.Schema.For<T>()
                .Identity(
                    Expression.Lambda<Func<T, object>>(
                        Expression.Convert(member.Body, typeof(object)),
                        member.Parameters
                    )
                );
    }
#pragma warning restore CS8714
}
