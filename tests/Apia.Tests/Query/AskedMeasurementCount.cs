using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// How many measurements there are, reached by asking <see cref="MeasurementCount"/>. It names the one
/// type it reads itself and leaves measurements to the query it asks, which names them in turn.
/// </summary>
public sealed class AskedMeasurementCount : IProjectionQuery<int>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(Post) };

    public async Task<int> Result(IRecall recall)
        => await recall.Vault<Post>().All().CountAsync() + await recall.Projection(new MeasurementCount());
}
