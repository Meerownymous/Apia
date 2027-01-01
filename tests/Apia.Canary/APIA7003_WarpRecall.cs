namespace WarpRecall;

public sealed class FeedQuery(int limit)
    : Apia.Query.AggregateQueryEnvelope<string>(
        new Apia.Query.TermedAggregateQuery<FeedQuery.Terms, string>(
            new Terms(limit),
            (_, recall) => recall.Entities<string>().All()
        )
    )
{
    public sealed record Terms(int Limit);
}

public sealed class FeedWarp()
    : Apia.Query.AggregateWarpEnvelope<FeedQuery.Terms, string>((_, recall, _) => recall.Entities<string>().All());
