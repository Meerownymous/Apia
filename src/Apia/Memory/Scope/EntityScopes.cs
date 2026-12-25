using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Apia.Memory.Blobs;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that cover one entity and its blobs.</summary>
public sealed class EntityScopes<TEntity>(IScope<TEntity> scope) : IScopes
{
    /// <summary>Scopes of one entity that allow reading, saving and removing where the statement holds.</summary>
    public EntityScopes(Expression<Func<TEntity, bool>> statement)
        : this(
            new GivenScope(statement)
        )
    {
    }

    /// <summary>Scopes of one entity with one rule for reading, saving and removing.</summary>
    public EntityScopes(Func<TEntity, bool> holds, Func<OneOf<Expression<Func<TEntity, bool>>, None>> condition)
        : this(
            new GivenScope(holds, condition)
        )
    {
    }

    /// <summary>Scopes of one entity made of the given functions.</summary>
    public EntityScopes(
        Func<TEntity, bool> canRead,
        Func<TEntity, bool> canWrite,
        Func<TEntity, bool> canDelete,
        Func<OneOf<ICondition<TEntity>, AllIncluded, NoneIncluded, None>> condition
    )
        : this(
            new GivenScope(canRead, canWrite, canDelete, condition)
        )
    {
    }

    /// <summary>Scopes of one entity made of the given functions, with the condition as an expression.</summary>
    // A lambda that gives None fits two constructors. The priority picks this one, for authors of scopes write
    // expressions.
    [OverloadResolutionPriority(1)]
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
        // Scopes are made for each request, so a map for this one value would cost more than it saves.
        typeof(T) == typeof(TEntity)
            // C# does not convert an interface to a union by itself, so FromT0 does it.
            ? OneOf<IScope<T>, None>.FromT0(
                OwnScope<T>()
            )
            : BlobsScope<T>();

    /// <summary>The scope of the entity, given as the scope that the caller asks for.</summary>
    private IScope<T> OwnScope<T>() =>
        // The method takes any entity and this class handles one, so only the type links the two.
#pragma warning disable STRICT1021
        (IScope<T>)scope;
#pragma warning restore STRICT1021

    /// <summary>The scope of the entity's blobs, or None for anything else.</summary>
    private OneOf<IScope<T>, None> BlobsScope<T>() =>
        typeof(T).IsAssignableTo(typeof(IBlob<TEntity>))
            ? DetailsScope<T>(scope)
            : new None(typeof(T));

    /// <summary>The scope of a blob, which allows what the scope of its details allows.</summary>
    private static BlobScope<T> DetailsScope<T>(IScope<TEntity> details) =>
        new(
            // The method takes any entity and this class handles one, so only the type links the two.
#pragma warning disable STRICT1022
            entity => entity is IBlob<TEntity> blob && details.CanRead(blob.Details()),
            entity => entity is IBlob<TEntity> blob && details.CanWrite(blob.Details()),
            entity => entity is IBlob<TEntity> blob && details.CanDelete(blob.Details())
#pragma warning restore STRICT1022
        );

    /// <summary>A scope made of the given functions.</summary>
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
            Func<OneOf<ICondition<TEntity>, AllIncluded, NoneIncluded, None>> condition
        )
            : base(canRead, canWrite, canDelete, condition)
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
