using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using Marten;
using Marten.Schema;
using Npgsql;
using Weasel.Postgresql;

namespace Apia.Postgres;

/// <summary>Memory in Postgres that uses Marten to store its entities.</summary>
/// <remarks>
/// Throws InvalidOperationException if the document store uses a different id member for an entity than its identity names.
/// </remarks>
public sealed class PostgresMemory : MemoryEnvelope
{
    private const int DEFAULT_POOL_SIZE = 20;

    private const int DEFAULT_PREPARED_STATEMENTS = 32;

    private const int MARTEN_AFFIX_LETTERS = 15;
    private const int DIGEST_DIGITS = 8;
    private const int KEPT_ALIAS_LETTERS =
        PostgresqlIdentifier.DefaultMaxLength - MARTEN_AFFIX_LETTERS - DIGEST_DIGITS - 1;

    /// <summary>Memory in the public schema, where it creates and updates its own tables.</summary>
    public PostgresMemory(string connection, params IBlueprint[] blueprints)
        : this(connection, "public", blueprints)
    {
    }

    /// <summary>Memory in a schema of the database.</summary>
    public PostgresMemory(string connection, string schema, params IBlueprint[] blueprints)
        : this(connection, schema, new EmptyWarps(), blueprints)
    {
    }

    /// <summary>Memory in a schema of the database, with warps.</summary>
    public PostgresMemory(string connection, string schema, IWarps warps, params IBlueprint[] blueprints)
        : this(connection, schema, _ => warps, blueprints)
    {
    }

    /// <summary>Memory in a schema of the database, with warps that are made from its Marten store.</summary>
    public PostgresMemory(
        string connection, string schema, Func<IDocumentStore, IWarps> documentsAsWarps, params IBlueprint[] blueprints
    )
        : this(connection, schema, documentsAsWarps, new EmptyChangeStagingStores<IDocumentSession>(), blueprints)
    {
    }

    /// <summary>Memory in a schema of the database, with added stores that use a Marten session.</summary>
    public PostgresMemory(
        string connection,
        string schema,
        Func<IDocumentStore, IWarps> documentsAsWarps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        params IBlueprint[] blueprints
    )
        : this(
            new Lazy<NpgsqlConnectionStringBuilder>(() => WithDefaultSettings(connection)),
            schema,
            documentsAsWarps,
            changeStagingStores,
            new ConcurrentDictionary<Type, MemberInfo>(),
            new ConcurrentDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>>(),
            new JoinedBlueprint(blueprints)
        )
    {
    }

    /// <summary>Memory in a Marten store, with one table for each kind of entity.</summary>
    public PostgresMemory(IDocumentStore store, IWarps warps, IGuard commits, params IBlueprint[] blueprints)
        : this(store, store, warps, commits, blueprints)
    {
    }

    /// <summary>Memory that recalls from one Marten store, while its branches read from and commit to another.</summary>
    public PostgresMemory(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IWarps warps,
        IGuard commits,
        params IBlueprint[] blueprints
    )
        : this(
            recallDocuments,
            memorizingDocuments,
            warps,
            commits,
            new EmptyChangeStagingStores<IDocumentSession>(),
            blueprints
        )
    {
    }

    /// <summary>Memory in a Marten store, with added stores that use a Marten session.</summary>
    public PostgresMemory(
        IDocumentStore store,
        IWarps warps,
        IGuard commits,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        params IBlueprint[] blueprints
    )
        : this(store, store, warps, commits, changeStagingStores, blueprints)
    {
    }

    /// <summary>Memory with one Marten store for the recall, another for its branches, and added stores.</summary>
    public PostgresMemory(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IWarps warps,
        IGuard commits,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        params IBlueprint[] blueprints
    )
        : base(
            new ImprintedMemory(
                RecallWarps(
                    warps,
                    recallDocuments,
                    memorizingDocuments,
                    new IdMemberVerifyingIdentities(
                        recallDocuments,
                        new IdMemberVerifyingIdentities(
                            memorizingDocuments,
                            new JoinedBlueprint(blueprints)
                                .Identities()
                        )
                    ),
                    changeStagingStores
                ),
                BranchWarps(
                    warps,
                    memorizingDocuments,
                    new IdMemberVerifyingIdentities(
                        recallDocuments,
                        new IdMemberVerifyingIdentities(
                            memorizingDocuments,
                            new JoinedBlueprint(blueprints)
                                .Identities()
                        )
                    ),
                    changeStagingStores
                ),
                new PostgresContents(memorizingDocuments),
                (identities, _) =>
                    MemoryOfTwoStores(
                        recallDocuments,
                        memorizingDocuments,
                        new RememberingIdentities(
                            new IdMemberVerifyingIdentities(
                                recallDocuments,
                                new IdMemberVerifyingIdentities(memorizingDocuments, identities)
                            )
                        ),
                        commits,
                        changeStagingStores,
                        new JoinedBlueprint(blueprints)
                    ),
                new JoinedBlueprint(blueprints)
            )
        )
    {
    }

    private PostgresMemory(
        Lazy<NpgsqlConnectionStringBuilder> settings,
        string schema,
        Func<IDocumentStore, IWarps> documentsAsWarps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IDictionary<Type, MemberInfo> idMembers,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
        IBlueprint blueprint
    )
        : this(
            settings,
            new Lazy<IDocumentStore>(() =>
                MartenStoreInSchema(
                    WithoutConnectionReset(settings.Value),
                    schema,
                    idMembers,
                    indexMembers
                )
            ),
            new Lazy<IWarps>(() =>
                documentsAsWarps(
                    MartenStoreInSchema(settings.Value.ConnectionString, schema, idMembers, indexMembers)
                )
            ),
            changeStagingStores,
            idMembers,
            indexMembers,
            blueprint
        )
    {
    }

    private PostgresMemory(
        Lazy<NpgsqlConnectionStringBuilder> settings,
        Lazy<IDocumentStore> documents,
        Lazy<IWarps> warps,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IDictionary<Type, MemberInfo> idMembers,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
        IBlueprint blueprint
    )
        : base(
            new ImprintedMemory(
                new MemberNotingWarps(
                    blueprint,
                    idMembers,
                    indexMembers,
                    new Lazy<IWarps>(() =>
                        RecallWarps(
                            warps.Value,
                            documents.Value,
                            documents.Value,
                            new MemberVerifyingIdentities(blueprint.Identities()),
                            changeStagingStores
                        )
                    )
                ),
                new MemberNotingWarps(
                    blueprint,
                    idMembers,
                    indexMembers,
                    new Lazy<IWarps>(() =>
                        BranchWarps(
                            warps.Value,
                            documents.Value,
                            new MemberVerifyingIdentities(blueprint.Identities()),
                            changeStagingStores
                        )
                    )
                ),
                new PostgresContents(documents),
                (identities, indexes) =>
                    MemoryOfOneStore(
                        documents.Value,
                        settings.Value,
                        identities,
                        indexes,
                        idMembers,
                        indexMembers,
                        changeStagingStores,
                        blueprint
                    ),
                blueprint
            )
        )
    {
    }

    private static JoinedWarps RecallWarps(
        IWarps given,
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    ) =>
        new(
            given,
            new PostgresCountWarp(recallDocuments, memorizingDocuments, identities, changeStagingStores)
                .AsWarps(),
            new NewestByKeyWarps(recallDocuments, memorizingDocuments, identities, changeStagingStores)
        );

    private static JoinedWarps BranchWarps(
        IWarps given,
        IDocumentStore memorizingDocuments,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    ) =>
        new(
            given,
            new NewestByKeyWarps(memorizingDocuments, memorizingDocuments, identities, changeStagingStores)
        );

    private static string WithoutConnectionReset(NpgsqlConnectionStringBuilder settings)
    {
        var unreset = new NpgsqlConnectionStringBuilder(settings.ConnectionString);
        if (!unreset.ShouldSerialize("No Reset On Close"))
            unreset.NoResetOnClose = true;
        return unreset.ConnectionString;
    }

    private static NpgsqlConnectionStringBuilder WithDefaultSettings(string connection)
    {
        var settings = new NpgsqlConnectionStringBuilder(connection);
        if (!settings.ShouldSerialize("Maximum Pool Size"))
            settings.MaxPoolSize = Math.Max(DEFAULT_POOL_SIZE, settings.MinPoolSize);
        if (!settings.ShouldSerialize("Max Auto Prepare"))
            settings.MaxAutoPrepare = DEFAULT_PREPARED_STATEMENTS;
        return settings;
    }

    private static IDocumentStore MartenStoreInSchema(
        string connection,
        string schema,
        IDictionary<Type, MemberInfo> members,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers
    ) =>
        DocumentStore.For(options =>
        {
            options.Connection(connection);
            options.DatabaseSchemaName = schema;
            options.Policies.ForAllDocuments(mapping =>
            {
                mapping.Alias = DigestSuffixed(mapping.Alias, $"{mapping.DocumentType}");
                if (members.TryGetValue(mapping.DocumentType, out var member))
                    mapping.IdMember = member;
                if (indexMembers.TryGetValue(mapping.DocumentType, out var indexes))
                {
                    AddExactColumns(mapping, indexes);
                    AddIndexes(mapping, indexes);
                }
            });
        });

    private static string DigestSuffixed(string alias, string fullName) =>
        string.Concat(
            alias.AsSpan(
                0,
                Math.Min(alias.Length, KEPT_ALIAS_LETTERS)
            ),
            "_",
            Convert.ToHexStringLower(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(fullName)
                )
            ).AsSpan(0, DIGEST_DIGITS)
        );

    private static void AddExactColumns(DocumentMapping mapping, IReadOnlyCollection<IReadOnlyList<MemberInfo>> indexes)
    {
        foreach (var member in
            indexes.SelectMany(index => index)
                .DistinctBy(member => member.Name)
                .Where(member => member.Name != mapping.IdMember?.Name)
                .Where(member =>
                    new IsKeptInColumn(member)
                        .Holds()
                )
        )
        {
            var column = mapping.DuplicateField([member]);
            column.ColumnName = $"member_{column.ColumnName}";
        }
    }

    private static void AddIndexes(DocumentMapping mapping, IReadOnlyCollection<IReadOnlyList<MemberInfo>> indexes)
    {
        foreach (var index in indexes)
        {
            var computedIndex = new ComputedIndex(
                mapping,
                index.Select(each => new[] { each })
                    .ToArray()
            );
            computedIndex.Name = PostgresqlIdentifier.Shorten(computedIndex.Name);
            mapping.Indexes.Add(computedIndex);
        }
    }

    private static IMemory MemoryOfOneStore(
        IDocumentStore documents,
        NpgsqlConnectionStringBuilder settings,
        IIdentities identities,
        IIndexes indexes,
        IDictionary<Type, MemberInfo> members,
        IDictionary<Type, IReadOnlyCollection<IReadOnlyList<MemberInfo>>> indexMembers,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IBlueprint blueprint
    ) =>
        MemoryOfTwoStores(
            documents,
            documents,
            new MemberVerifyingIdentities(identities),
            new ProcessGuard(new SemaphoreSlim(settings.MaxPoolSize, settings.MaxPoolSize)),
            new MemberNotingStagingStores(
                identities,
                members,
                new IndexNotingStagingStores(
                    indexes,
                    indexMembers,
                    changeStagingStores
                )
            ),
            blueprint
        );

    private static IMemory MemoryOfTwoStores(
        IDocumentStore recallDocuments,
        IDocumentStore memorizingDocuments,
        IIdentities identities,
        IGuard commits,
        IChangeStagingStores<IDocumentSession> changeStagingStores,
        IBlueprint blueprint
    )
    {
        var stores = ReadOnlyStores(memorizingDocuments, memorizingDocuments, identities, changeStagingStores);
        var countTable = new PostgresCountTable(memorizingDocuments);
        var recallCountTable = new PostgresCountTable(recallDocuments);
        return new AsMemory(
            new AsRecall(
                new AllStoredEntities(
                    new ImprintedStores(
                        blueprint,
                        ReadOnlyStores(recallDocuments, memorizingDocuments, identities, changeStagingStores),
                        new PostgresCountedReads(
                            recallDocuments,
                            session => SessionStores(session, memorizingDocuments, identities, changeStagingStores),
                            recallCountTable
                        ),
                        new PostgresCommitCounts(
                            recallDocuments.LightweightSession(),
                            recallCountTable
                        )
                    )
                )
            ),
            new StoreMemorizing(
                new ImprintedStores(
                    blueprint,
                    stores,
                    new PostgresCountedReads(
                        memorizingDocuments,
                        session => SessionStores(session, memorizingDocuments, identities, changeStagingStores),
                        countTable
                    ),
                    new PostgresCommitCounts(
                        memorizingDocuments.LightweightSession(),
                        countTable
                    )
                ),
                identities,
                new RetryingCommit(
                    stores,
                    new TurnTakingCommit(
                        commits,
                        new BundlingCommit(
                            memorizingDocuments,
                            changeStagingStores,
                            new CountTableCreatingCommit(
                                countTable,
                                new PostgresCommit(
                                    memorizingDocuments,
                                    identities,
                                    changeStagingStores,
                                    blueprint,
                                    countTable
                                )
                            )
                        )
                    )
                )
            )
        );
    }

    private static IStores ReadOnlyStores(
        IDocumentStore documents,
        IDocumentStore memorizingDocuments,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    ) =>
        new IdentityVerifyingStores(
            identities,
            new TableCreatingStores(
                memorizingDocuments,
                new WriteForbiddingPostgresStores(
                    documents.LightweightSession(),
                    identities,
                    changeStagingStores
                )
            )
        );

    private static IStores SessionStores(
        IDocumentSession session,
        IDocumentStore memorizingDocuments,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    ) =>
        new IdentityVerifyingStores(
            identities,
            new TableCreatingStores(
                memorizingDocuments,
                new PostgresStores(session, identities, changeStagingStores)
            )
        );

    /// <summary>Stores that create missing tables before each read.</summary>
    private sealed class TableCreatingStores(IDocumentStore documents, IStores inner) : IStores
    {
        public IStore<T> Store<T>() =>
            new TableCreatingStore<T>(
                documents,
                inner.Store<T>()
            );

        /// <summary>Store that creates missing tables before each read.</summary>
        private sealed class TableCreatingStore<T>(IDocumentStore documents, IStore<T> inner)
            : StoreEnvelope<T>(
                id =>
                    StoreAfterTableCreation(documents, inner)
                        .Then(() => inner.Entity(id)),
                ids =>
                    StoreAfterTableCreation(documents, inner)
                        .Then(() => inner.Versions(ids)),
                () =>
                    EntitiesAfterTableCreation(documents, inner, store => store.All()),
                conditions =>
                    EntitiesAfterTableCreation(documents, inner, store => store.Matching(conditions)),
                inner.Write
            )
        {
            private static async Task<IStore<T>> StoreAfterTableCreation(IDocumentStore documents, IStore<T> inner)
            {
                foreach (var mapped in documents.Options.AllKnownDocumentTypes())
                    await documents.Storage.Database.EnsureStorageExistsAsync(mapped.DocumentType);
                return inner;
            }

            private static async IAsyncEnumerable<T> EntitiesAfterTableCreation(
                IDocumentStore documents,
                IStore<T> inner,
                Func<IStore<T>, IAsyncEnumerable<T>> storeAsEntities
            )
            {
                await foreach (
                    var entity in
                        storeAsEntities(
                            await StoreAfterTableCreation(documents, inner)
                        )
                )
                    yield return entity;
            }
        }
    }
}
