namespace WarpTerms;

public sealed class FeedWarp()
    : Apia.Query.AggregateWarpEnvelope<int, string>((_, _, _) => System.Linq.AsyncEnumerable.Empty<string>());
