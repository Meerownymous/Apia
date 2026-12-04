using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// A backend's own answer to <see cref="UnnamedMeasurements"/>, standing in for a hand-written
/// statement: one measurement, read from nothing, so the query's own implementation stays unasked.
/// </summary>
public sealed class HandWrittenMeasurements : IAggregateOverride<UnnamedMeasurements, Measurement>
{
    public IAsyncEnumerable<Measurement> Results(UnnamedMeasurements query, IRecall recall)
        => new[] { new Measurement(Guid.NewGuid(), 21.5) }.ToAsyncEnumerable();
}
