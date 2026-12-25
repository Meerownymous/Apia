using Apia.Query;

namespace Apia.Tests.Query;

/// <summary>A query with one result, which is the number of times it was asked.</summary>
public sealed class TimesAskedResultsQuery(List<int> askings) : AggregateQueryEnvelope<int>(_ =>
{
    askings.Add(askings.Count + 1);
    return AsyncEnumerable.Repeat(askings.Count, 1);
});
