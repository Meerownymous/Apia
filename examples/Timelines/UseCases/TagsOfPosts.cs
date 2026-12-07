using Apia.Memory;
using Apia.Query;
using Timelines.Entities;

namespace Timelines.UseCases;

/// <summary>Every tag on any of the posts.</summary>
public sealed record TagsOfPosts(IReadOnlyCollection<Guid> PostIds) : IAggregateQuery<Tag>
{
    public IAsyncEnumerable<Tag> Results(IRecall recall)
        => recall.Vault<Tag>().Matching(tag => PostIds.Contains(tag.PostId));
}
