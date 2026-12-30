using System.Text.RegularExpressions;
using Marten;
using Npgsql;

// Marten only accepts notnull types. The warning is turned off here, so the library above doesn't need this constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>Rows that a Marten query reads, narrowed by the function.</summary>
public sealed class QueryRows<T>(IDocumentStore documents, Func<IQueryable<T>, IQueryable<T>> entitiesAsNarrowed)
    : RowsEnvelope(parameters => QueryAsRowsSource(documents, entitiesAsNarrowed, parameters))
{
    private static async Task<string> QueryAsRowsSource(
        IDocumentStore documents,
        Func<IQueryable<T>, IQueryable<T>> entitiesAsNarrowed,
        NpgsqlParameterCollection parameters
    )
    {
        await using var session = documents.QuerySession();
        await session.Database.EnsureStorageExistsAsync(typeof(T));
        await using var command = entitiesAsNarrowed(session.Query<T>())
            .ToCommand();
        var prefix = $"rows{parameters.Count}_";
        foreach (NpgsqlParameter parameter in command.Parameters)
        {
            var renamed = parameter.Clone();
            renamed.ParameterName = $"{prefix}{parameter.ParameterName}";
            parameters.Add(renamed);
        }
        return $"({WithAllColumns(WithPrefixedParameters(command.CommandText, prefix))})";
    }

    private static string WithPrefixedParameters(string statement, string prefix) =>
        Regex.Replace(statement, @":(p\d+)", $":{prefix}$1");

    private static string WithAllColumns(string statement) =>
        Regex.Replace(statement, @"select d\.data(, d\.\w+)* from", "select d.* from")
            .TrimEnd(';');
}
