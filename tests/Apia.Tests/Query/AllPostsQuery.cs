using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Every post there is.</summary>
public sealed class AllPostsQuery() : AggregateQueryEnvelope<Post>(recall =>
    recall.All<Post>()
);
