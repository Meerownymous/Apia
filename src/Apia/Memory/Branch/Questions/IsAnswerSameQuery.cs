using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>Whether a query still gives the same answer.</summary>
public sealed class IsAnswerSameQuery<T>(IProjectionQuery<T> query, T answer)
    : ProjectionQueryEnvelope<bool>(recall => IsSame(query, answer, recall))
    where T : IEquatable<T>
{
    public override string ToString() =>
        // A Stale commit prints the question whose answer changed, and we look for the query there.
        $"{query}";

    private static async Task<bool> IsSame(IProjectionQuery<T> query, T answer, IRecall recall)
    {
        bool same;
        try
        {
            same = answer.Equals(
                await query.Result(recall)
            );
        }
        catch (Exception)
        {
            // It gave an answer before, so a failure is another one.
            same = false;
        }
        return same;
    }
}
