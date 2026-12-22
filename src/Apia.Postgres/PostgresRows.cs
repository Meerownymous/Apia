using System.Text.RegularExpressions;
using Apia.Memory.Entities;
using Marten;
using Npgsql;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>The rows of the entities that meet the condition, which throws where it lies outside the condition language.</summary>
public sealed class PostgresRows<T>(IDocumentStore documents, ICondition<T> condition) : IRows
{
    public async Task<string> Source(NpgsqlParameterCollection parameters)
    {
        await using var session = documents.QuerySession();
        await session.Database.EnsureStorageExistsAsync(typeof(T));
        await using var command = session.Query<T>()
            .Where(
                new EnumComparingCondition<T>(
                    new LanguageVerifyingCondition<T>(
                        new ValueResolvingCondition<T>(
                            condition.Statement()
                        ).Statement()
                    ).Statement()
                ).Statement()
            ).ToCommand();
        // A statement may read several rows of this kind, so each takes names of its own.
        var prefix = $"rows{parameters.Count}_";
        foreach (NpgsqlParameter parameter in command.Parameters)
        {
            var renamed = parameter.Clone();
            renamed.ParameterName = $"{prefix}{parameter.ParameterName}";
            parameters.Add(renamed);
        }
        return $"({Renamed(command.CommandText, prefix)})";
    }

    /// <summary>The statement of Marten with all columns, the prefix ahead of the name of each parameter.</summary>
    private static string Renamed(string statement, string prefix) =>
        // Marten selects the document alone, and an indexed member is read by its column.
        $"select d.*{Regex.Replace(statement[statement.IndexOf(" from ", StringComparison.Ordinal)..], @":(p\d+)", $":{prefix}$1")}"
            .TrimEnd(';');
}
