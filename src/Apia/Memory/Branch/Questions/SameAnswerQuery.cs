using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>
/// A query for whether the given one answers with the given answer, which it does not where it throws; it prints as
/// the given one does.
/// </summary>
public sealed class SameAnswerQuery<T>(IProjectionQuery<T> query, T answer)
    : ProjectionQueryEnvelope<bool>(recall => IsSame(query, answer, recall))
    where T : IEquatable<T>
{
    public override string ToString() => $"{query}";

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
