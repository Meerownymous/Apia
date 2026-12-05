using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Every measurement, read by an aggregate that names posts as its read types: the mistake a query's declaration catches.</summary>
public sealed class UnnamedMeasurements : IAggregateQuery<Measurement>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(Post) };

    public IAsyncEnumerable<Measurement> Results(IRecall recall) => recall.Vault<Measurement>().All();
}
