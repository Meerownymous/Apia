using Apia.Memory;

namespace Apia.Query;

/// <summary>Every entity of type T, the question a branch remembers when its use case streams a whole vault.</summary>
public sealed class AllEntities<T>() : AggregateQueryEnvelope<T>(recall => recall.All<T>())
{
    public override string ToString() =>
        $"AllEntities {{ EntityType = {typeof(T).Name} }}";
}
