using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>Whether a query still gives the same answer.</summary>
public sealed class IsAnswerSameQuery<T>(IProjectionQuery<T> query, T answer)
    : ProjectionQueryEnvelope<bool>(async recall =>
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
    })
    where T : IEquatable<T>
{
    public override string ToString() =>
        $"{query}";
}
