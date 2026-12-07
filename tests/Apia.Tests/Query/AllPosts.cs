using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Every post there is, read through the vault and therefore through any scope in force.</summary>
public sealed class AllPosts() : AggregateQueryEnvelope<Post>(
    new AsAggregateQuery<Post>(recall => recall.Vault<Post>().All())
);
