using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Every post there is, read through the entities and therefore through any scope in force.</summary>
public sealed class AllPostsQuery() : AggregateQueryEnvelope<Post>(recall =>
    recall.All<Post>()
);
