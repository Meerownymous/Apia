using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A query that gives the number of times it was asked.</summary>
public sealed class TimesAskedQuery(List<int> askings) : ProjectionQueryEnvelope<int>(_ =>
{
    askings.Add(askings.Count + 1);
    return Task.FromResult(askings.Count);
});
