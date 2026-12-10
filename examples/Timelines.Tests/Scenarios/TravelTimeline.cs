using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Timelines;
using Timelines.Web.Visitors;

namespace Timelines.Tests.Scenarios;

/// <summary>A travel timeline of the given visitor, under the given id.</summary>
public sealed class TravelTimeline(Visitor visitor, Guid timelineId, params IBelonging<Timeline>[] belongings)
    : PlantableEnvelope(() =>
        new Seed<Timeline>(
            new Timeline(
                timelineId,
                new VisitorIdentity()
                    .Of(visitor),
                "Travel"
            ),
            belongings
        )
    );
