using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Images;
using Timelines.UseCases.Posts;

namespace Timelines.UseCases.Timelines.ImagePosting;

/// <summary>Posts the given picture with a caption into a timeline of a person.</summary>
public sealed class TimelineImagePosting(IMemorizing memorizing, Func<DateTime> now, IContent picture)
    : UseCaseEnvelope<TimelineImagePosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var image = NewImage(wish, picture);
        var post = NewPost(wish, image.Details().ImageId, now);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                Acceptable(wish),
                () => Refusal(wish)
            ).Then(async () =>
            {
                await branch.Save(post);
                await branch.Save(image);
                return await branch.Commit() is { Value: Stale stale } ? stale : post;
            });
    })
{
    /// <summary>A person's wish to keep a picture with its caption in one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, string Caption, string MediaType);

    /// <summary>The reason why the picture cannot be posted.</summary>
    private static Unacceptable Refusal(Wish wish) =>
        new($"An image cannot be remembered from raw data in {wish.MediaType}.");

    /// <summary>The post that the wish asks for, with the image, posted now.</summary>
    private static Post NewPost(Wish wish, Guid imageId, Func<DateTime> now) =>
        new(
            Guid.NewGuid(),
            wish.TimelineId,
            wish.OwnerId,
            PostKind.Text,
            wish.Caption,
            now(),
            new PostContent(ContentKind.Image, imageId)
        );

    /// <summary>The image that the wish asks for, with the picture as its raw data.</summary>
    private static IBlob<Image> NewImage(Wish wish, IContent picture) =>
        new AsBlob<Image>(
            new Image(Guid.NewGuid(), wish.OwnerId, wish.MediaType),
            picture
        );

    /// <summary>Whether the media type is a picture that a browser shows without running any code.</summary>
    private static bool Acceptable(Wish wish) =>
        wish.MediaType is "image/jpeg" or "image/png" or "image/gif" or "image/webp" or "image/avif";
}
