using Marten;
using Npgsql;

namespace Apia.Tests.Postgres;

/// <summary>Rows of an entity's table as text, ordered by id.</summary>
// Versions and write times are left out, because they always differ.
public sealed class StoredRows<T>(IDocumentSession session) : IAsyncEnumerable<string>
{
    public async IAsyncEnumerator<string> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        var table = session.DocumentStore.Options.FindOrResolveDocumentType(typeof(T))
            .TableName.QualifiedName;
        await using var rows = await session.ExecuteReaderAsync(
            new NpgsqlCommand(
                $"select (to_jsonb(d) - 'mt_version' - 'mt_last_modified')::text from {table} d order by d.id"
            ),
            cancellationToken
        );
        while (await rows.ReadAsync(cancellationToken))
            yield return rows.GetString(0);
    }
}
