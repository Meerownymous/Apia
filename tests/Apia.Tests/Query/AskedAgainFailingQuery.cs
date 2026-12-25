using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A query that gives 1 the first time and throws every later time.</summary>
public sealed class AskedAgainFailingQuery(List<int> askings) : ProjectionQueryEnvelope<int>(_ =>
{
    askings.Add(askings.Count + 1);
    return askings.Count == 1
        ? Task.FromResult(1)
        : Task.FromException<int>(
            new InvalidOperationException("asked again")
        );
});
