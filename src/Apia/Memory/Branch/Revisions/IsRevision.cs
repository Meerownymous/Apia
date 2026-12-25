namespace Apia.Memory.Branch.Revisions;

/// <summary>The fact that an entity is the revision of another entity.</summary>
public sealed class IsRevision(Type entity)
    : FactEnvelope(() =>
        entity.IsGenericType && entity.GetGenericTypeDefinition() == typeof(Revision<>)
    );
