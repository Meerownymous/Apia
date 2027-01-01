namespace ForeignTerms;

public sealed record Terms(int Limit);

public sealed class FeedQuery(int limit)
    : Apia.Query.AggregateQueryEnvelope<string>(
        new Apia.Query.TermedAggregateQuery<Terms, string>(
            new Terms(limit),
            (_, _) => System.Linq.AsyncEnumerable.Empty<string>()
        )
    );
