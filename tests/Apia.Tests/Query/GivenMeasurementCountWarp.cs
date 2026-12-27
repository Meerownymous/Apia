using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="MeasurementCountQuery"/> that always gives the same count.</summary>
public sealed class GivenMeasurementCountWarp(int count) : ProjectionWarpEnvelope<NoTerms<MeasurementCountQuery>, int>(
    (_, _, scopes) =>
    {
        // It stands for a statement that reads measurements, so it asks for their scope.
        new IsInScope<Measurement>(scopes)
            .Statement();
        return Task.FromResult(count);
    }
);
