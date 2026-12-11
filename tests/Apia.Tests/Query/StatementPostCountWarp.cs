using Apia.Memory.Scope;
using Apia.Tests.Entities;
using Npgsql;

namespace Apia.Tests.Query;

/// <summary>
/// A warp of <see cref="PostCountQuery"/> counting the author's posts by a statement in the given schema of the database
/// at the connection string.
/// </summary>
public sealed class StatementPostCountWarp(string connection, string schema) : PostCountQuery.WarpEnvelope(
    async (authorId, _) =>
    {
        await using var database = NpgsqlDataSource.Create(connection);
        await using var statement = database.CreateCommand(
            $"select count(*)::int from {schema}.mt_doc_post where data->>'AuthorId' = '{authorId}'"
        );
        return await statement.ExecuteScalarAsync() is int count ? count : 0;
    },
    scopes => scopes.Covers<Post>()
);
