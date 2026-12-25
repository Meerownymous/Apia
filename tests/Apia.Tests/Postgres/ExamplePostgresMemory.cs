using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Identity;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>A memory in the given Marten stores, without warps, which runs four commits at once.</summary>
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
    /// <summary>A memory of the example entities that reads and commits in one Marten store.</summary>
    public ExamplePostgresMemory(IDocumentStore documents) : this(documents, documents) { }

    /// <summary>A memory of the example entities, whose recall reads another Marten store than its branches.</summary>
    public ExamplePostgresMemory(IDocumentStore recallDocuments, IDocumentStore memorizingDocuments)
        : this(recallDocuments, memorizingDocuments, new ExampleBlueprint())
    {
    }

    /// <summary>A memory of the blueprint that reads and commits in one Marten store.</summary>
    public ExamplePostgresMemory(IDocumentStore documents, IBlueprint blueprint) : this(documents, documents, blueprint) { }
}
