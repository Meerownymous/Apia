using System.Linq.Expressions;
using Apia.Kinds;
using Apia.Memory.Blobs;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that cover one entity, and its blobs as well.</summary>
public sealed class EntityScopes<TEntity>(IScope<TEntity> scope) : IScopes
{
    private readonly PresetKindValues<IScope<TEntity>> scopes = new(scope);

    /// <summary>Scopes of one entity whose entities may be read, saved and removed where they meet the statement.</summary>
    public EntityScopes(Expression<Func<TEntity, bool>> statement)
        : this(
            new GivenScope(statement)
        )
    {
    }

    /// <summary>Scopes of one entity whose entities may be read, saved and removed alike.</summary>
    public EntityScopes(Func<TEntity, bool> holds, Func<OneOf<Expression<Func<TEntity, bool>>, None>> condition)
        : this(
            new GivenScope(holds, condition)
        )
    {
    }

    /// <summary>Scopes of one entity that answer as the given functions do.</summary>
    public EntityScopes(
        Func<TEntity, bool> canRead,
        Func<TEntity, bool> canWrite,
        Func<TEntity, bool> canDelete,
        Func<OneOf<Expression<Func<TEntity, bool>>, None>> condition
    )
        : this(
            new GivenScope(canRead, canWrite, canDelete, condition)
        )
    {
    }

    public OneOf<IScope<T>, None> Scope<T>() =>
        scopes.KeptValue<IScope<T>>()
            .Match(
                // C# converts no interface to a union by itself, so the scope found takes FromT0.
                static own => OneOf<IScope<T>, None>.FromT0(own),
                _ => BlobsScope<T>()
            );

    /// <summary>The scope of the blobs of the entity, or None for any other kind.</summary>
    private OneOf<IScope<T>, None> BlobsScope<T>() =>
        typeof(T).IsAssignableTo(typeof(IBlob<TEntity>))
            ? DetailsScope<T>(scope)
            : new None(typeof(T));

    /// <summary>The scope of a blob, which lets it be where the scope of its details lets them be.</summary>
    private static BlobScope<T> DetailsScope<T>(IScope<TEntity> details) =>
        new(
            // The interface is open to any entity and this class is made for one, so the type alone links the two.
#pragma warning disable STRICT1022
            entity => entity is IBlob<TEntity> blob && details.CanRead(blob.Details()),
            entity => entity is IBlob<TEntity> blob && details.CanWrite(blob.Details()),
            entity => entity is IBlob<TEntity> blob && details.CanDelete(blob.Details())
#pragma warning restore STRICT1022
        );

    /// <summary>A scope that answers as the given functions do.</summary>
    private sealed class GivenScope : ScopeEnvelope<TEntity>
    {
        public GivenScope(Expression<Func<TEntity, bool>> statement) : base(statement)
        {
        }

        public GivenScope(Func<TEntity, bool> holds, Func<OneOf<Expression<Func<TEntity, bool>>, None>> condition)
            : base(holds, condition)
        {
        }

        public GivenScope(
            Func<TEntity, bool> canRead,
            Func<TEntity, bool> canWrite,
            Func<TEntity, bool> canDelete,
            Func<OneOf<Expression<Func<TEntity, bool>>, None>> condition
        )
            : base(canRead, canWrite, canDelete, condition)
        {
        }
    }
}
