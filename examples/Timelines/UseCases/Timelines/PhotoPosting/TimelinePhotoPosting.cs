using Apia;
using Apia.Blobs;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Photos;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.PhotoPosting;

/// <summary>Posts the given picture into a timeline of the person, its caption as the post and the picture as the photo of that post.</summary>
public sealed class TimelinePhotoPosting(IBranches branches, Func<DateTime> now, IContent picture)
    : UseCaseEnvelope<TimelinePhotoPosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = branches.Branch();
        var known = await branch.Recall()
            .Entity<Timeline>(wish.TimelineId)
            .Match(_ => true, _ => false);
        var acceptable = Acceptable(wish);
        var post = NewPost(wish, now);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Require(acceptable, () => Refusal(wish))
            .Then(async () =>
            {
                await branch.Save(post);
                await branch.Save(
                    Photo(post, wish, picture)
                );
                return await branch.Commit() is { Value: Stale stale } ? stale : post;
            });
    })
{
    /// <summary>A person's wish to remember a picture with its caption in one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, string Caption, string MediaType);

    /// <summary>Why the picture of the wish cannot be remembered.</summary>
    private static Unacceptable Refusal(Wish wish) =>
        new($"A photo cannot be remembered from raw data in {wish.MediaType}.");

    /// <summary>The post the wish asks for, posted at this moment.</summary>
    private static Post NewPost(Wish wish, Func<DateTime> now) =>
        new(Guid.NewGuid(), wish.TimelineId, wish.OwnerId, PostKind.Photo, wish.Caption, now());

    /// <summary>The photo of the post, kept under the post's id.</summary>
    private static AsBlob<Photo> Photo(Post post, Wish wish, IContent picture) =>
        new(
            post.PostId,
            new Photo(wish.MediaType),
            picture
        );

    /// <summary>Whether the raw data is an image.</summary>
    private static bool Acceptable(Wish wish) => wish.MediaType.StartsWith("image/", StringComparison.Ordinal);
}
