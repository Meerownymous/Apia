using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Identity;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>Memory in Marten stores, without warps, that runs four commits at once.</summary>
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
    /// <summary>Memory of the example entities that reads and commits in one Marten store.</summary>
    public ExamplePostgresMemory(IDocumentStore documents) : this(documents, documents) { }

    /// <summary>Memory of the example entities, whose recall reads another Marten store than its branches.</summary>
    public ExamplePostgresMemory(IDocumentStore recallDocuments, IDocumentStore memorizingDocuments)
        : this(recallDocuments, memorizingDocuments, new ExampleBlueprint())
    {
    }

    /// <summary>Memory of the blueprint that reads and commits in one Marten store.</summary>
    public ExamplePostgresMemory(IDocumentStore documents, IBlueprint blueprint) : this(documents, documents, blueprint) { }
}
