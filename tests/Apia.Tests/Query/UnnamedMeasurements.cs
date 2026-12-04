using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// Every measurement there is, read by an aggregate that names posts as the types it reads. The read
/// it makes stands outside what it named, which is the mistake a query's declaration catches.
/// </summary>
public sealed class UnnamedMeasurements : IAggregateQuery<Measurement>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(Post) };

    public IAsyncEnumerable<Measurement> Results(IRecall recall) => recall.Vault<Measurement>().All();
}
