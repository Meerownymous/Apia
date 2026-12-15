using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts there are, added to the measurements <see cref="MeasurementCountQuery"/> counts.</summary>
public sealed class PostAndMeasurementCountQuery() : ProjectionQueryEnvelope<int>(
    new TermedProjectionQuery<PostAndMeasurementCountQuery.Terms, int>(
        new Terms(),
        async (_, recall) =>
            await recall.Entities<Post>()
                .All()
                .CountAsync() + await recall.Projection(new MeasurementCountQuery())
    )
)
{
    /// <summary>No value: the query counts every post and every measurement.</summary>
    public sealed record Terms;
}
