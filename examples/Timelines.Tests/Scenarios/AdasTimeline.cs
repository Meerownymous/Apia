using Apia.Seeding;
using Timelines.UseCases;
using Timelines.UseCases.Posts;
using Timelines.UseCases.Posts.ByOwnerAndTag;
using Timelines.UseCases.Posts.ByTimeline;
using Timelines.UseCases.Posts.Deletion;
using Timelines.UseCases.Posts.SharedQueries;
using Timelines.UseCases.Posts.Tagging;
using Timelines.UseCases.Tags;
using Timelines.UseCases.Tags.SharedQueries;
using Timelines.UseCases.Timelines;
using Timelines.UseCases.Timelines.ByOwner;
using Timelines.UseCases.Timelines.Creation;
using Timelines.UseCases.Timelines.Deletion;
using Timelines.UseCases.Timelines.Posting;
using Timelines.Web.Visitors;

namespace Timelines.Tests.Scenarios;

/// <summary>A travel timeline of the visitor ada, under the id the test asks the website for.</summary>
public sealed class AdasTimeline(Guid timelineId, params IBelonging<Timeline>[] belongings) : PlantableEnvelope(
    new Seed<Timeline>(
        new Timeline(
            timelineId,
            new OwnerIdentityOfVisitor()
                .Of(
                    new Visitor("ada")
                ),
            "Travel"
        ),
        belongings
    )
);
