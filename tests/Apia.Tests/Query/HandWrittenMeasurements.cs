using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="UnnamedMeasurements"/>: one measurement, leaving the query's own implementation unasked.</summary>
public sealed class HandWrittenMeasurements : IAggregateOverride<UnnamedMeasurements, Measurement>
{
    public IAsyncEnumerable<Measurement> Results(UnnamedMeasurements query, IRecall recall)
        => new[] { new Measurement(Guid.NewGuid(), 21.5) }.ToAsyncEnumerable();
}
