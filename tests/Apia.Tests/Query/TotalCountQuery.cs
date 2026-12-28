using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Number of posts and measurements together.</summary>
// Asks <see cref="MeasurementCountQuery"/> for the measurements.
public sealed class TotalCountQuery() : ProjectionQueryEnvelope<int>(
    new UntermedProjectionQuery<TotalCountQuery, int>(async recall =>
        await recall.Entities<Post>()
            .All()
            .CountAsync() + await recall.Projection(new MeasurementCountQuery())
    )
);
