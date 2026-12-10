using Apia.Test.Shared.Seeding;
using Timelines.UseCases.Timelines;
using Timelines.Web.Visitors;

namespace Timelines.Tests.Scenarios;

/// <summary>A travel timeline of the visitor ada, under the id the test asks the website for.</summary>
public sealed class AdasTimeline(Guid timelineId, params IBelonging<Timeline>[] belongings) : PlantableEnvelope(() =>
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
