using Apia.Memory.Branch.Counts;
using Apia.Scalar;

namespace Apia.Tests.Counting;

/// <summary>Commit count of an entity, from the given counted reads.</summary>
public sealed class EntityCommitCount<T>(ICountedReads reads)
    : ScalarEnvelope<Task<long>>(async () =>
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
    });
