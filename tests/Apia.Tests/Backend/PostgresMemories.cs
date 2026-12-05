using Apia.Memory;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using JasperFx;
using Marten;
using Npgsql;

namespace Apia.Tests.Backend;

/// <summary>The Postgres backend at the given connection, each memory in a schema and a small pool of its own, committing as widely as that pool.</summary>
public sealed class PostgresMemories(string connection, int pool = 12) : ITheoryMemories
{
    public IMemory Memory(IOverrides overrides)
        => new PostgresMemory(
            DocumentStore.For(options =>
            {
                options.Connection(Pooled(connection, pool));
                options.AutoCreateSchemaObjects = AutoCreate.All;
                options.DatabaseSchemaName = $"apia_{Guid.NewGuid():N}";
                options.Schema.For<User>().Identity(user => user.UserId);
                options.Schema.For<Post>().Identity(post => post.PostId);
                options.Schema.For<Comment>().Identity(comment => comment.CommentId);
                options.Schema.For<Measurement>().Identity(measurement => measurement.MeasurementId);
                options.Schema.For<Note>().Identity(note => note.NoteId);
            }),
            new ExampleIdentities(),
            overrides,
            new ProcessGuard(new SemaphoreSlim(pool, pool)));

    private static string Pooled(string connection, int pool)
        => new NpgsqlConnectionStringBuilder(connection)
        {
            MaxPoolSize = pool,
            ConnectionIdleLifetime = 1,
            ConnectionPruningInterval = 1
        }.ConnectionString;
}
