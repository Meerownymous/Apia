using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Apia.Memory.Blobs;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that cover one entity and its blobs.</summary>
public sealed class EntityScopes<TEntity>(IScope<TEntity> scope) : IScopes
{
    /// <summary>Reading, saving and removing are allowed if the statement holds.</summary>
    public EntityScopes(Expression<Func<TEntity, bool>> statement)
        : this(
            new GivenScope(statement)
        )
    {
    }

    /// <summary>One rule for reading, saving and removing.</summary>
    public EntityScopes(Func<TEntity, bool> holds, Func<OneOf<Expression<Func<TEntity, bool>>, None>> condition)
        : this(
            new GivenScope(holds, condition)
        )
    {
    }

    /// <summary>Rules made of functions.</summary>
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

    /// <summary>Rules made of functions, the condition as an expression.</summary>
    // A lambda that gives None fits two constructors, the priority picks this one.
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

    /// <summary>Scope of the entity, typed as the caller asks.</summary>
    private IScope<T> OwnScope<T>() =>
        // The method takes any entity and this class handles one, so only the type links the two.
#pragma warning disable STRICT1021
        (IScope<T>)scope;
#pragma warning restore STRICT1021

    /// <summary>Scope of the entity's blobs, or None for anything else.</summary>
    private OneOf<IScope<T>, None> BlobsScope<T>() =>
        typeof(T).IsAssignableTo(typeof(IBlob<TEntity>))
            ? DetailsScope<T>(scope)
            : new None(typeof(T));

    /// <summary>Scope of a blob that allows what the scope of its details allows.</summary>
    private static BlobScope<T> DetailsScope<T>(IScope<TEntity> details) =>
        new(
            // The method takes any entity and this class handles one, so only the type links the two.
#pragma warning disable STRICT1022
            entity => entity is IBlob<TEntity> blob && details.CanRead(blob.Details()),
            entity => entity is IBlob<TEntity> blob && details.CanWrite(blob.Details()),
            entity => entity is IBlob<TEntity> blob && details.CanDelete(blob.Details())
#pragma warning restore STRICT1022
        );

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
