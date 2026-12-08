using Apia;
using Apia.Memory.Branch;
using Timelines.UseCases.Tags.SharedQueries;

namespace Timelines.UseCases.Tags;

/// <summary>Deletes every tag on any of the posts.</summary>
public sealed class TagsOfPostsDeletion(IReadOnlyCollection<Guid> postIds) : IChange
{
    public async Task Stage(IBranch branch)
    {
        await foreach (var tag in
            branch.Aggregate(
                new TagsOfPostsQuery(postIds)
            )
        )
            await branch.Delete<Tag>(tag.TagId);
    }
}
