using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Identity;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>A Postgres memory over the given Marten stores, which commits four at once and has no warps.</summary>
public sealed class ExamplePostgresMemory(
    IDocumentStore recallDocuments, IDocumentStore memorizingDocuments, IBlueprint blueprint
)
    : MemoryEnvelope(
        new PostgresMemory(
            recallDocuments,
            memorizingDocuments,
            new EmptyWarps(),
            new ProcessGuard(
                new SemaphoreSlim(4, 4)
            ),
            blueprint
        )
    )
{
    /// <summary>The memory of the example entities that reads and commits through one Marten store.</summary>
    public ExamplePostgresMemory(IDocumentStore documents) : this(documents, documents) { }

    /// <summary>The memory of the example entities whose recall reads a Marten store of its own.</summary>
    public ExamplePostgresMemory(IDocumentStore recallDocuments, IDocumentStore memorizingDocuments)
        : this(recallDocuments, memorizingDocuments, new ExampleBlueprint())
    {
    }

    /// <summary>The memory of the blueprint that reads and commits through one Marten store.</summary>
    public ExamplePostgresMemory(IDocumentStore documents, IBlueprint blueprint) : this(documents, documents, blueprint) { }
}
