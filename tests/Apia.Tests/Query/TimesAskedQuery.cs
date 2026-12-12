using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>The number of times it has been asked, noting each ask in the given list.</summary>
public sealed class TimesAskedQuery(List<int> askings) : ProjectionQueryEnvelope<int>(_ =>
{
    askings.Add(askings.Count + 1);
    return Task.FromResult(askings.Count);
});
