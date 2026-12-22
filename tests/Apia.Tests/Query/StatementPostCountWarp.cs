using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;
using Marten;
using Npgsql;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="PostCountQuery"/> counting the author's posts by a statement on their table in a Marten store.
/// </summary>
public sealed class StatementPostCountWarp(IDocumentStore documents) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    async (terms, _, scopes) =>
    {
        // Its statement reads posts, so it asks their scope, and answers within no scope that covers them.
        new IsInScope<Post>(scopes)
            .Statement();
        await using var connection = documents.Storage.Database.CreateConnection();
        await connection.OpenAsync();
        await using var statement = new NpgsqlCommand(
            $"select count(*)::int from {documents.Options.Schema.For<Post>()} where data->>'AuthorId' = '{terms.AuthorId}'",
            connection
        );
        return Convert.ToInt32(
            await statement.ExecuteScalarAsync()
        );
    }
);
