using Apia.Test.Shared.Planting;
using Timelines.UseCases.Timelines;
using Timelines.Web.Visitors;

namespace Timelines.Tests.Scenarios;

/// <summary>Travel timeline of a visitor.</summary>
public sealed class TravelTimeline(Visitor visitor, Guid timelineId, params IBelonging<Timeline>[] belongings)
    : PlantableEnvelope(() =>
        new PlantableEntity<Timeline>(
            new Timeline(
                timelineId,
                new VisitorIdentity()
                    .Of(visitor),
                "Travel"
            ),
            belongings
        )
    );
