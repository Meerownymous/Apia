using Marten;
using Npgsql;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>All rows in the table of one entity.</summary>
public sealed class AllPostgresRows<T>(IDocumentStore documents) : IRows
{
    public async Task<string> Source(NpgsqlParameterCollection parameters)
    {
        await documents.Storage.Database.EnsureStorageExistsAsync(typeof(T));
        return $"{documents.Options.Schema.For<T>()}";
    }
}
