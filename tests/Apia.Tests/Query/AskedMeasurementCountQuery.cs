using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many posts there are, added to the measurements <see cref="MeasurementCountQuery"/> counts.</summary>
public sealed class AskedMeasurementCountQuery() : ProjectionQueryEnvelope<int>(async recall =>
    await recall.Vault<Post>()
        .All()
        .CountAsync() + await recall.Projection(new MeasurementCountQuery())
);
