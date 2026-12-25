using Apia.Indexes;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Postgres;
using Apia.Tests.Entities;

namespace Apia.Tests.Postgres;

/// <summary>A memory in a schema, whose blueprint has an index of posts by author.</summary>
public sealed class IndexedPostMemory(string connection, string schema)
    : MemoryEnvelope(
        new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EntityBlueprint<Post>(
                post => post.PostId,
                new EntityIndexes<Post>(post => post.AuthorId)
            )
        )
    );
