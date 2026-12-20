using Apia;
using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Videos;

namespace Timelines.UseCases.Timelines.VideoPosting;

/// <summary>Posts the given footage into a timeline of the person, as the video that a post with the caption shows.</summary>
public sealed class TimelineVideoPosting(IMemorizing memorizing, Func<DateTime> now, IContent footage)
    : UseCaseEnvelope<TimelineVideoPosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(async (wish, answer) =>
    {
        var branch = memorizing.NewBranch();
        var known = await branch.Recall()
            .Entities<Timeline>()
            .Entity(wish.TimelineId)
            .Match(timeline => true, _ => false);
        var video = NewVideo(wish, footage);
        var post = NewPost(wish, video.Details().VideoId, now);
        return await answer.Require(known, () => new NoSuchTimeline(wish.TimelineId))
            .Require(
                Acceptable(wish),
                () => Refusal(wish)
            ).Then(async () =>
            {
                await branch.Save(post);
                await branch.Save(video);
                // Match cannot infer its result from these cases.
#pragma warning disable STRICT1022
                return await branch.Commit() is { Value: Stale stale } ? stale : post;
#pragma warning restore STRICT1022
            });
    })
{
    /// <summary>A person's wish to remember a video with its caption in one of their timelines.</summary>
    public sealed record Wish(Guid OwnerId, Guid TimelineId, string Caption, string MediaType);

    /// <summary>Why the footage of the wish cannot be remembered.</summary>
    private static Unacceptable Refusal(Wish wish) =>
        new($"A video cannot be remembered from raw data in {wish.MediaType}.");

    /// <summary>The post the wish asks for, showing the video and posted at this moment.</summary>
    private static Post NewPost(Wish wish, Guid videoId, Func<DateTime> now) =>
        new(
            Guid.NewGuid(),
            wish.TimelineId,
            wish.OwnerId,
            PostKind.Text,
            wish.Caption,
            now(),
            new PostContent(ContentKind.Video, videoId)
        );

    /// <summary>The video of the wish, its footage the given one.</summary>
    private static IBlob<Video> NewVideo(Wish wish, IContent footage) =>
        new AsBlob<Video>(
            new Video(Guid.NewGuid(), wish.OwnerId, wish.MediaType),
            footage
        );

    /// <summary>Whether the raw data is in a media type of a video that a browser plays without running anything.</summary>
    private static bool Acceptable(Wish wish) =>
        wish.MediaType is "video/mp4" or "video/webm" or "video/ogg" or "video/quicktime";
}
