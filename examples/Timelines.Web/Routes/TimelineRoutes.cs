using Apia;
using Apia.Identity;
using Apia.Memory;
using Timelines.Clock;
using Timelines.UseCases.Posts.Data;
using Timelines.UseCases.Timelines.Data;
using Timelines.UseCases.Timelines.OwnedTimelineListing;
using Timelines.UseCases.Timelines.TimelineCreation;
using Timelines.UseCases.Timelines.TimelineDeletion;
using Timelines.UseCases.Timelines.TimelineListing;
using Timelines.UseCases.Timelines.TimelinePosting;
using Timelines.Web.Visitors;

namespace Timelines.Web.Routes;

/// <summary>A visitor's timelines: see them, start one, read one, post into it and forget it.</summary>
public sealed class TimelineRoutes(IMemory memory, IClock clock) : IRoutes
{
    private readonly IIdentity<Visitor> owner = new OwnerIdOfVisitor();

    public void Map(IEndpointRouteBuilder application)
    {
        var timelines = application.MapGroup("/people/{person}/timelines");
        timelines.MapGet("", Owned);
        timelines.MapPost("", Started);
        timelines.MapGet("/{timelineId:guid}/posts", Listed);
        timelines.MapPost("/{timelineId:guid}/posts", Posted);
        timelines.MapDelete("/{timelineId:guid}", Forgotten);
    }

    private Task<IReadOnlyList<Timeline>> Owned(string person) =>
        new OwnedTimelineListing(memory.Recall())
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
        new TimelineListing(memory.Recall())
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
        new TimelinePosting(memory.Branches(), clock)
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

    private Task<IResult> Forgotten(string person, Guid timelineId) =>
        new TimelineDeletion(memory.Branches())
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
