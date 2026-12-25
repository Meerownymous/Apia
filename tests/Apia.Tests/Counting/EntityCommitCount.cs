using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Counting;

/// <summary>Commit count of an entity, from the given counted reads.</summary>
public sealed class EntityCommitCount<T>(ICountedReads reads) : ICount
{
    public async Task<long> Number()
    {
        var counts = new List<long>();
        await foreach (var _ in
            reads.Entities<T>((count, _) =>
            {
                counts.Add(count);
                return AsyncEnumerable.Empty<T>();
            })
        ) { }
        return counts.Single();
    }
}
