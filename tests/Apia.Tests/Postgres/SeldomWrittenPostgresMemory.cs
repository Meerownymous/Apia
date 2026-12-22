using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Tests.Entities;

namespace Apia.Tests.Postgres;

/// <summary>A memory in the given schema, whose posts are seldom written.</summary>
public sealed class SeldomWrittenPostgresMemory(string connection, string schema)
    : MemoryEnvelope(
        new PostgresMemory(
            $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1",
            schema,
            new EntityBlueprint<Post>(post => post.PostId)
                .SeldomWritten()
        )
    );
