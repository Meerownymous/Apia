using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;
using Npgsql;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="PostCountQuery"/> counting the author's posts by a statement in the given schema of the database
/// at the connection string.
/// </summary>
public sealed class StatementPostCountWarp(string connection, string schema) : ProjectionWarpEnvelope<PostCountQuery.Terms, int>(
    async (terms, _, scopes) =>
    {
        // Its statement reads posts, so it asks their scope, and answers within no scope that covers them.
        new IsInScope<Post>(scopes)
            .Statement();
        await using var database = NpgsqlDataSource.Create(connection);
        await using var statement = database.CreateCommand(
            $"select count(*)::int from {schema}.mt_doc_post where data->>'AuthorId' = '{terms.AuthorId}'"
        );
        return Convert.ToInt32(
            await statement.ExecuteScalarAsync()
        );
    }
);
