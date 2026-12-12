using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>One result, the number of times it has been asked, noting each ask in the given list.</summary>
public sealed class TimesAskedResultsQuery(List<int> askings) : AggregateQueryEnvelope<int>(_ =>
{
    askings.Add(askings.Count + 1);
    return AsyncEnumerable.Repeat(askings.Count, 1);
});
