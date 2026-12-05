using System.Linq.Expressions;
using System.Text;
using Apia.Memory;

namespace Apia.Query;

/// <summary>Every entity of type T satisfying all given conditions, the question a branch remembers when its use case streams a narrowed vault.</summary>
public sealed record MatchingEntities<T>(IReadOnlyList<Expression<Func<T, bool>>> Conditions) : IAggregateQuery<T>
{
    public IAsyncEnumerable<T> Results(IRecall recall) => recall.Vault<T>().Matching(Conditions.ToArray());

    private bool PrintMembers(StringBuilder builder)
    {
        builder
            .Append("EntityType = ").Append(typeof(T).Name)
            .Append(", Conditions = [").Append(string.Join(", ", Statements(Conditions))).Append(']');
        return true;
    }

    private static IEnumerable<string> Statements(IEnumerable<Expression<Func<T, bool>>> conditions)
        => conditions.Select(condition => condition.ToString());
}
