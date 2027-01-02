using Apia.Memory;
using Apia.Query;
using Eluvion.Craft;
using Replycate;

namespace Apia.Eluvion;

/// <summary>Done once the storage answers a read of an entity, or a TimeoutException after the given limit.</summary>
// Any failure of the read is thrown as it is.
public sealed class AnsweredRead<T>(IRecall recall, TimeSpan limit, TimeProvider time)
    : CraftEnvelope<ValueTuple, Done>(async (_, cancel) =>
    {
        await recall.Projection(new IsBackendReachableQuery<T>())
            .WaitAsync(limit, time, cancel);
        return new Done();
    });
