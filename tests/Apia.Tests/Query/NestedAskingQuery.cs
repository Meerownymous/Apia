using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>Query that asks another query like itself, down to a given depth.</summary>
public sealed class NestedAskingQuery(int depth, List<int> askings) : ProjectionQueryEnvelope<int>(
    recall =>
        depth == 0
            ? Task.FromResult(
                NoteAsk(askings)
            )
            : recall.Projection(new NestedAskingQuery(depth - 1, askings))
)
{
    private const int LOWEST_ANSWER = 0;

    private static int NoteAsk(List<int> askings)
    {
        askings.Add(askings.Count + 1);
        return LOWEST_ANSWER;
    }
}
