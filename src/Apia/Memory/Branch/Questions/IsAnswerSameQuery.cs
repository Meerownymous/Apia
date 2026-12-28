using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>Whether a query still gives the same answer.</summary>
public sealed class IsAnswerSameQuery<T>(IProjectionQuery<T> query, T answer)
    : ProjectionQueryEnvelope<bool>(recall => IsSame(query, answer, recall))
    where T : IEquatable<T>
{
    public override string ToString() =>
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
            same = false;
        }
        return same;
    }
}
