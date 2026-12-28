using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="MeasurementCountQuery"/> that always gives the same count.</summary>
public sealed class GivenMeasurementCountWarp(int count) : ProjectionWarpEnvelope<NoTerms<MeasurementCountQuery>, int>(
    (_, _, scopes) =>
    {
        new IsInScope<Measurement>(scopes)
            .Statement();
        return Task.FromResult(count);
    }
);
