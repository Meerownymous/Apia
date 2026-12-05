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

/// <summary>
/// The Postgres backend, against the database the given connection string names. Marten is told which
/// member of each example entity carries its id, and every memory gets a schema of its own so that two
/// runs cannot read each other's entities.
/// <para>
/// Every memory brings a pool of its own, and a suite running its classes in parallel holds as many
/// pools as it has memories. A stock postgres:16 takes a hundred clients in all, so each pool is kept
/// small by default and its idle connections are given back within the second. The turn each memory
/// commits through is as wide as its pool, which is what the pool can carry; a suite that wants another
/// width states another pool.
/// </para>
/// </summary>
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
