using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>An answer of 1 the first time it is asked, and a failure each time after, noting each ask in the given list.</summary>
public sealed class AskedAgainFailingQuery(List<int> askings) : ProjectionQueryEnvelope<int>(_ =>
{
    askings.Add(askings.Count + 1);
    return askings.Count == 1
        ? Task.FromResult(1)
        : Task.FromException<int>(
            new InvalidOperationException("asked again")
        );
});
