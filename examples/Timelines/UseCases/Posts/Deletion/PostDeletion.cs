using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Videos;

namespace Timelines.UseCases.Posts.Deletion;

/// <summary>Deletes a post of the person together with its tags, and the images and videos it shows that no other post shows.</summary>
public sealed class PostDeletion(IMemorizing memorizing)
    : UseCaseEnvelope<PostDeletion.Wish, OneOf<Deleted, NoSuchPost, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var foundPost = await branch.Recall()
            .Entities<Post>()
            .Entity(wish.PostId);
        var forgottenPosts = foundPost.Match(post => new[] { post }, _ => []);
        return await answer.Require(
            foundPost.Match(post => true, _ => false),
            () => new NoSuchPost(wish.PostId)
        ).Then(async () =>
        {
            await branch.Delete<Post>(wish.PostId);
            await DeleteTags(branch, wish.PostId);
            await DeleteUnshownBlobs(branch, forgottenPosts);
            // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
            return await branch.Commit() is { Value: Stale stale } ? stale : new Deleted(wish.PostId);
#pragma warning restore STRICT1022
        });
    })
{
    /// <summary>A person's wish to forget one of their posts.</summary>
    public sealed record Wish(Guid OwnerId, Guid PostId);

    /// <summary>Deletes every tag on the post.</summary>
    private static async Task DeleteTags(IBranch branch, Guid postId)
    {
        await foreach (var tag in
            branch.Aggregate(
                new TagsByPostsQuery([postId])
            )
        )
            await branch.Delete<Tag>(tag.TagId);
    }

    /// <summary>Deletes the images and videos of the given posts that no post of the branch shows.</summary>
    private static async Task DeleteUnshownBlobs(IBranch branch, IReadOnlyCollection<Post> forgottenPosts)
    {
        // The posts are deleted already, so the query finds the posts that stay.
        await foreach (var content in
            branch.Aggregate(
                new UnshownContentsQuery(forgottenPosts)
            )
        )
            await (
                content.Kind == ContentKind.Image
                    ? branch.Delete<IBlob<Image>>(content.BlobId)
                    : branch.Delete<IBlob<Video>>(content.BlobId)
            );
    }
}
