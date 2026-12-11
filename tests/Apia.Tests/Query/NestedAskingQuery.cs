using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A query that asks one more of itself in each level below, down to the given depth, the lowest answering <see cref="LOWEST_ANSWER"/> and noting each ask in the given list.</summary>
public sealed class NestedAskingQuery(int depth, List<int> askings) : ProjectionQueryEnvelope<int>(
    recall =>
        depth == 0
            ? Task.FromResult(
                LowestAnswerNotingAsk(askings)
            )
            : recall.Projection(
                new NestedAskingQuery(depth - 1, askings)
            )
)
{
    private const int LOWEST_ANSWER = 0;

    private static int LowestAnswerNotingAsk(List<int> askings)
    {
        askings.Add(askings.Count + 1);
        return LOWEST_ANSWER;
    }
}
