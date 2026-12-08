using Apia.Blobs;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory;
using Apia;
using OneOf;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.PhotoPosting;
using Timelines.UseCases.Timelines.Posting;
using Timelines.UseCases.Timelines;
using Timelines.UseCases;
using Timelines.Web.Visitors;

namespace Timelines.Web.Routes;

/// <summary>A visitor's timelines: see them, start one, read one, post into it, post a photo into it and forget it.</summary>
public sealed class TimelineRoutes(IMemory memory, Func<DateTime> now) : IRoutes
{
    private readonly IIdentity<Visitor> owner = new OwnerIdentityOfVisitor();

    public void Map(IEndpointRouteBuilder application)
    {
        var timelines = application.MapGroup("/people/{person}/timelines");
        timelines.MapGet("", Owned);
        timelines.MapPost("", Started);
        timelines.MapGet("/{timelineId:guid}/posts", Listed);
        timelines.MapPost("/{timelineId:guid}/posts", Posted);
        timelines.MapPost("/{timelineId:guid}/photos", PhotoPosted);
        timelines.MapDelete("/{timelineId:guid}", Forgotten);
    }

    private Task<IReadOnlyList<Timeline>> Owned(string person) =>
        new TimelinesByOwner(memory.Recall())
            .Run(
                new(
                    Id(person)
                )
            );

    private Task<IResult> Started(string person, NewTimeline timeline) =>
        new TimelineCreation(memory.Branches())
            .Run(
                new(
                    Id(person),
                    timeline.Title
                )
            )
            .Match(
                started => Results.Ok(started),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    private Task<IResult> Listed(string person, Guid timelineId) =>
        new OwnedUseCase<PostsByTimeline.Wish, OneOf<IReadOnlyList<PostAndLabels>, NoSuchTimeline>>(
            memory,
            wish => wish.OwnerId,
            owned => new PostsByTimeline(owned.Recall())
        )
            .Run(
                new(
                    Id(person),
                    timelineId
                )
            )
            .Match(
                posts => Results.Ok(posts),
                _ => Results.NotFound()
            );

    private Task<IResult> Posted(string person, Guid timelineId, NewPost post) =>
        new OwnedUseCase<TimelinePosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(
            memory,
            wish => wish.OwnerId,
            owned => new TimelinePosting(owned.Branches(), now)
        )
            .Run(
                new(
                    Id(person),
                    timelineId,
                    post.Kind,
                    post.Content
                )
            )
            .Match(
                posted => Results.Ok(posted),
                _ => Results.NotFound(),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    /// <summary>The photo whose picture is the request's body, streamed into the memory as it arrives.</summary>
    private Task<IResult> PhotoPosted(string person, Guid timelineId, string caption, HttpRequest request) =>
        new OwnedUseCase<TimelinePhotoPosting.Wish, OneOf<Post, NoSuchTimeline, Unacceptable, Stale>>(
            memory,
            wish => wish.OwnerId,
            owned =>
                new TimelinePhotoPosting(
                    owned.Branches(),
                    now,
                    new GivenContent(request.Body)
                )
        )
            .Run(
                new(
                    Id(person),
                    timelineId,
                    caption,
                    request.ContentType ?? string.Empty
                )
            )
            .Match(
                posted => Results.Ok(posted),
                _ => Results.NotFound(),
                unacceptable => Results.BadRequest(unacceptable),
                _ => Results.Conflict()
            );

    private Task<IResult> Forgotten(string person, Guid timelineId) =>
        new OwnedUseCase<TimelineDeletion.Wish, OneOf<Deleted, NoSuchTimeline, Stale>>(
            memory,
            wish => wish.OwnerId,
            owned => new TimelineDeletion(owned.Branches())
        )
            .Run(
                new(
                    Id(person),
                    timelineId
                )
            )
            .Match(
                _ => Results.NoContent(),
                _ => Results.NotFound(),
                _ => Results.Conflict()
            );

    private Guid Id(string person) =>
        owner.Of(
            new Visitor(person)
        );

    /// <summary>What a visitor sends to start a timeline.</summary>
    private sealed record NewTimeline(string Title);

    /// <summary>What a visitor sends to remember something in a timeline.</summary>
    private sealed record NewPost(PostKind Kind, string Content);
}
