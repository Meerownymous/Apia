using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts there are, added to the measurements <see cref="MeasurementCountQuery"/> counts.</summary>
public sealed class PostAndMeasurementCountQuery() : ProjectionQueryEnvelope<int>(async recall =>
    await recall.All<Post>()
        .CountAsync() + await recall.Projection(new MeasurementCountQuery())
);
