using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>Number of times this query was asked.</summary>
public sealed class TimesAskedQuery(List<int> askings) : ProjectionQueryEnvelope<int>(_ =>
{
    askings.Add(askings.Count + 1);
    return Task.FromResult(askings.Count);
});
