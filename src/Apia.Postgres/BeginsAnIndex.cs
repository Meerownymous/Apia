using System.Reflection;
using Apia.Null;
using Marten.Schema;
using Weasel.Postgresql.Tables;

namespace Apia.Postgres;

/// <summary>Whether an index of the entity begins with the member.</summary>
public sealed class BeginsAnIndex(IDocumentType entity, MemberInfo member)
    : FactEnvelope(() =>
        entity is DocumentMapping mapping
            && FirstColumns(mapping)
                .Intersect(
                    new IndexExpressions(mapping, [member])
                        .Select(WithoutParentheses)
                ).Any()
    )
{
    private static IEnumerable<string> FirstColumns(DocumentMapping mapping) =>
        mapping.Indexes.Where(index => string.IsNullOrEmpty(index.Predicate))
            .SelectMany(FirstColumn)
            .Select(WithoutParentheses);

    private static IEnumerable<string> FirstColumn(IndexDefinition index) =>
        new NullFallback<string[]>(
            index.Columns,
            () => []
        ).Value()
            .Take(1);

    private static string WithoutParentheses(string expression) =>
        expression.StartsWith('(') && expression.EndsWith(')')
            ? expression[1..^1]
            : expression;
}
