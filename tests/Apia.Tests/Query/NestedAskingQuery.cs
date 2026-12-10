using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A query that asks one more of itself in each level below, down to the given depth, the lowest answering 0 and noting each ask in the given list.</summary>
public sealed class NestedAskingQuery(int depth, List<int> askings) : ProjectionQueryEnvelope<int>(
    recall =>
        depth == 0
            ? Task.FromResult(
                NotedAsk(askings)
            )
            : recall.Projection(
                new NestedAskingQuery(depth - 1, askings)
            )
)
{
    private static int NotedAsk(List<int> askings)
    {
        askings.Add(askings.Count + 1);
        return 0;
    }
}
