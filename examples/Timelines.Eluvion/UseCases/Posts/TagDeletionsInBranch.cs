using Apia;
using Apia.Memory.Branch;
using Eluvion.Effect;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;

namespace Timelines.Eluvion.UseCases.Posts;

/// <summary>Effect that stages every tag on the posts to be deleted.</summary>
public sealed class TagDeletionsInBranch(IBranch branch) : EffectEnvelope<Post[]>(async posts =>
{
    await foreach (var tag in
        branch.Aggregate(
            new TagsByPostsQuery(
                posts.Select(post => post.PostId)
                    .ToList()
            )
        )
    )
        await branch.Delete<Tag>(tag.TagId);
});
