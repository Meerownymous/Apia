namespace Apia.Query;

/// <summary>A query for every entity of type T.</summary>
public sealed class AllEntitiesQuery<T>() : AggregateQueryEnvelope<T>(recall => recall.All<T>())
{
    public override string ToString() =>
        $"AllEntitiesQuery {{ EntityType = {typeof(T).Name} }}";
}
