using System.Text.RegularExpressions;
using Marten;
using Npgsql;

// Marten accepts only notnull types. The warning is turned off here, so the library above does not need this
// constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>The rows that a Marten query reads, limited by the given function.</summary>
public sealed class QueryRows<T>(IDocumentStore documents, Func<IQueryable<T>, IQueryable<T>> entitiesAsNarrowed)
    : RowsEnvelope(parameters => RowsSource(documents, entitiesAsNarrowed, parameters))
{
    /// <summary>The query as SQL that fits after <c>from</c>.</summary>
    // Its values are added to the parameters.
    private static async Task<string> RowsSource(
        IDocumentStore documents,
        Func<IQueryable<T>, IQueryable<T>> entitiesAsNarrowed,
        NpgsqlParameterCollection parameters
    )
    {
        await using var session = documents.QuerySession();
        await session.Database.EnsureStorageExistsAsync(typeof(T));
        await using var command = entitiesAsNarrowed(session.Query<T>())
            .ToCommand();
        // One statement may read several rows like these, so each gets parameter names of its own.
        var prefix = $"rows{parameters.Count}_";
        foreach (NpgsqlParameter parameter in command.Parameters)
        {
            var renamed = parameter.Clone();
            renamed.ParameterName = $"{prefix}{parameter.ParameterName}";
            parameters.Add(renamed);
        }
        return $"({RowsStatement(command.CommandText, prefix)})";
    }

    /// <summary>The SQL of Marten with all columns, and with this prefix before each parameter name.</summary>
    private static string RowsStatement(string statement, string prefix) =>
        // Marten selects only the document, and its class in a hierarchy. But an indexed member is read from its
        // column, so all columns are needed.
        // For a condition on an array, Marten starts with a WITH, so the select is not always at the start.
        Regex.Replace(
            Regex.Replace(statement, @":(p\d+)", $":{prefix}$1"),
            @"select d\.data(, d\.\w+)* from",
            "select d.* from"
        ).TrimEnd(';');
}
