namespace Apia.Query;

/// <summary>Whether the backend answers a read of an entity.</summary>
// If the backend doesn't answer, the query throws the failure of the read.
public sealed class IsBackendReachableQuery<T>()
    : ProjectionQueryEnvelope<bool>(async recall =>
        {
            await recall.Entities<T>()
                .Entity(Guid.NewGuid());
            return true;
        }
    );
