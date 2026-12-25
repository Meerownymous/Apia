namespace Apia.Query;

/// <summary>Every entity.</summary>
public sealed class AllEntitiesQuery<T>() : AggregateQueryEnvelope<T>(recall =>
    recall.Entities<T>()
        .All()
)
{
    public override string ToString() =>
        $"AllEntitiesQuery {{ Entity = {typeof(T)} }}";
}
