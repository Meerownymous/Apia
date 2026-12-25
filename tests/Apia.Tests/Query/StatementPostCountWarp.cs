using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;
using Marten;
using Npgsql;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="PostCountQuery"/> that counts the author's posts with an SQL statement.</summary>
public sealed class StatementPostCountWarp(IDocumentStore documents) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    async (terms, _, scopes) =>
    {
        // The statement reads posts, so the warp asks for their scope. It ignores the condition, so it answers
        // correctly only without one.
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
