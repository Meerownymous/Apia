using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using JasperFx;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>Marten store for users and posts that closes idle connections early.</summary>
public sealed class ExampleDocumentStore : DocumentStore
{
    /// <summary>Marten store in a new schema of the server.</summary>
    public ExampleDocumentStore(IServer server) : this(server.ConnectionString()) { }

    /// <summary>Marten store in a new schema of the database.</summary>
    public ExampleDocumentStore(string connection) : this(connection, $"apia_{Guid.NewGuid():N}") { }

    /// <summary>Marten store in a new schema of the server, with further options.</summary>
    public ExampleDocumentStore(IServer server, Action<StoreOptions> configured)
        : this(server.ConnectionString(), $"apia_{Guid.NewGuid():N}", configured)
    {
    }

    public ExampleDocumentStore(string connection, string schema) : this(connection, schema, _ => { }) { }

    /// <summary>Marten store in this schema, with further options.</summary>
    public ExampleDocumentStore(string connection, string schema, Action<StoreOptions> configured)
        : base(
            MartenOptions(connection, schema, configured)
        )
    {
    }

    private static StoreOptions MartenOptions(string connection, string schema, Action<StoreOptions> configured)
    {
        var options = new StoreOptions();
        options.Connection($"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1");
        options.AutoCreateSchemaObjects = AutoCreate.All;
        options.DatabaseSchemaName = schema;
        options.Schema.For<User>()
            .Identity(user => user.UserId);
        options.Schema.For<Post>()
            .Identity(post => post.PostId);
        configured(options);
        return options;
    }
}
