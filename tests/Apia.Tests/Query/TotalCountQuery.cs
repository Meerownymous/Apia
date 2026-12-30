using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Number of posts and measurements together.</summary>
// It asks <see cref="MeasurementCountQuery"/> for the measurements.
public sealed class TotalCountQuery() : ProjectionQueryEnvelope<int>(
    new UntermedProjectionQuery<TotalCountQuery, int>(async recall =>
    {
        var postCount = await recall.Entities<Post>()
            .All()
            .CountAsync();
        return postCount + await recall.Projection(new MeasurementCountQuery());
    })
);
