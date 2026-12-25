namespace Apia.Memory.Branch.Revisions;

/// <summary>The fact that an entity is a revision, such as <c>Revision&lt;Post&gt;</c>.</summary>
public sealed class IsRevision(Type entity)
    : FactEnvelope(() =>
        entity.IsGenericType && entity.GetGenericTypeDefinition() == typeof(Revision<>)
    );
