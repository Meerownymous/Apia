using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>How many measurements there are, asked of <see cref="MeasurementCount"/>.</summary>
public sealed class AskedMeasurementCount : IProjectionQuery<int>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(Post) };

    public async Task<int> Result(IRecall recall)
        => await recall.Vault<Post>().All().CountAsync() + await recall.Projection(new MeasurementCount());
}
