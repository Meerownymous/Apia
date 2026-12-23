using System.Text.RegularExpressions;
using Marten;
using Npgsql;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>The rows that a query of Marten reads, narrowed by the given function.</summary>
public sealed class QueryRows<T>(IDocumentStore documents, Func<IQueryable<T>, IQueryable<T>> entitiesAsNarrowed)
    : RowsEnvelope(parameters => RowsSource(documents, entitiesAsNarrowed, parameters))
{
    /// <summary>The rows of the narrowed query as a source, whose values join the parameters.</summary>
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
        // A statement may read several rows of this kind, so each takes names of its own.
        var prefix = $"rows{parameters.Count}_";
        foreach (NpgsqlParameter parameter in command.Parameters)
        {
            var renamed = parameter.Clone();
            renamed.ParameterName = $"{prefix}{parameter.ParameterName}";
            parameters.Add(renamed);
        }
        return $"({RowsStatement(command.CommandText, prefix)})";
    }

    /// <summary>The statement of Marten with all columns, the prefix ahead of the name of each parameter.</summary>
    private static string RowsStatement(string statement, string prefix) =>
        // Marten selects the document, and its kind in a hierarchy, but an indexed member is read by its column. A
        // condition over a member array has Marten put a WITH ahead, so the select may stand further in.
        Regex.Replace(
            Regex.Replace(statement, @":(p\d+)", $":{prefix}$1"),
            @"select d\.data(, d\.\w+)* from",
            "select d.* from"
        ).TrimEnd(';');
}
