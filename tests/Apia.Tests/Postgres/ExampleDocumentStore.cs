using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using JasperFx;
using Marten;

namespace Apia.Tests.Postgres;

/// <summary>A Marten store that keeps users and posts under their ids and lets go of idle connections.</summary>
public sealed class ExampleDocumentStore : DocumentStore
{
    /// <summary>The Marten store over a fresh schema of the server.</summary>
    public ExampleDocumentStore(IServer server) : this(server.ConnectionString()) { }

    /// <summary>The Marten store over a fresh schema of the database at the connection string.</summary>
    public ExampleDocumentStore(string connection) : this(connection, $"apia_{Guid.NewGuid():N}") { }

    /// <summary>The Marten store over a fresh schema of the server, its options changed further as the action does.</summary>
    public ExampleDocumentStore(IServer server, Action<StoreOptions> configured)
        : this(server.ConnectionString(), $"apia_{Guid.NewGuid():N}", configured)
    {
    }

    /// <summary>The Marten store over the given schema of the database at the connection string.</summary>
    public ExampleDocumentStore(string connection, string schema) : this(connection, schema, _ => { }) { }

    /// <summary>The Marten store over the given schema, its options changed further as the action does.</summary>
    public ExampleDocumentStore(string connection, string schema, Action<StoreOptions> configured)
        : base(
            MartenOptions(connection, schema, configured)
        )
    {
    }

    /// <summary>The options of a store over the schema, changed further as the action does.</summary>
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
