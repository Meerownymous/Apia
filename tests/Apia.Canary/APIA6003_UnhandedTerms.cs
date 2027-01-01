namespace UnhandedTerms;

public sealed class FeedQuery()
    : Apia.Query.AggregateQueryEnvelope<string>(_ => System.Linq.AsyncEnumerable.Empty<string>())
{
    public sealed record Terms(int Limit);
}
