using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Apia.Memory.Blobs;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that cover one entity and its blobs.</summary>
public sealed class EntityScopes<TEntity>(IScope<TEntity> scope) : IScopes
{
    /// <summary>Reading, saving and removing are allowed if the statement is true.</summary>
    public EntityScopes(Expression<Func<TEntity, bool>> statement)
        : this(new GivenScope(statement))
    {
    }

    /// <summary>One rule for reading, saving and removing.</summary>
    public EntityScopes(Func<TEntity, bool> holds, Func<OneOf<Expression<Func<TEntity, bool>>, None>> condition)
        : this(new GivenScope(holds, condition))
    {
    }

    /// <summary>Rules made of functions.</summary>
    public EntityScopes(
        Func<TEntity, bool> canRead,
        Func<TEntity, bool> canWrite,
        Func<TEntity, bool> canDelete,
        Func<OneOf<ICondition<TEntity>, AllIncluded, NoneIncluded, None>> condition
    )
        : this(new GivenScope(canRead, canWrite, canDelete, condition))
    {
    }

    /// <summary>Rules made of functions, with the condition as an expression.</summary>
    // A lambda that returns None fits two constructors, and the priority picks this one.
    [OverloadResolutionPriority(1)]
    public EntityScopes(
        Func<TEntity, bool> canRead,
        Func<TEntity, bool> canWrite,
        Func<TEntity, bool> canDelete,
        Func<OneOf<Expression<Func<TEntity, bool>>, None>> condition
    )
        : this(new GivenScope(canRead, canWrite, canDelete, condition))
    {
    }

    public OneOf<IScope<T>, None> Scope<T>() =>
        typeof(T) == typeof(TEntity)
            ? OneOf<IScope<T>, None>.FromT0(OwnScope<T>())
            : BlobScopeOrNone<T>();

    private IScope<T> OwnScope<T>() =>
#pragma warning disable SNIP1021_Cast
        (IScope<T>)scope;
#pragma warning restore SNIP1021_Cast

    private OneOf<IScope<T>, None> BlobScopeOrNone<T>() =>
        typeof(T).IsAssignableTo(typeof(IBlob<TEntity>))
            ? DetailsScope<T>(scope)
            : typeof(T) == typeof(BlobPiece<TEntity>)
                ? PieceScope<T>(scope)
                : UnfinishedScopeOrNone<T>();

    private OneOf<IScope<T>, None> UnfinishedScopeOrNone<T>() =>
        typeof(T) == typeof(UnfinishedBlob<IBlob<TEntity>>)
            ? UnfinishedDetailsScope<T>(scope)
            : typeof(T) == typeof(UnfinishedBlob<TEntity>)
                ? new UnfinishedScope<T>(scope)
                : new None(typeof(T));

    private static BlobScope<T> DetailsScope<T>(IScope<TEntity> details) =>
        new(
#pragma warning disable SNIP1022_ClassQuestion
            entity => entity is IBlob<TEntity> blob && details.CanRead(blob.Details()),
            entity => entity is IBlob<TEntity> blob && details.CanWrite(blob.Details()),
            entity => entity is IBlob<TEntity> blob && details.CanDelete(blob.Details())
#pragma warning restore SNIP1022_ClassQuestion
        );

    private static BlobScope<T> PieceScope<T>(IScope<TEntity> details) =>
        new(
#pragma warning disable SNIP1022_ClassQuestion
            entity => entity is BlobPiece<TEntity> piece && details.CanRead(piece.Details),
            entity => entity is BlobPiece<TEntity> piece && details.CanWrite(piece.Details),
            entity => entity is BlobPiece<TEntity> piece && details.CanDelete(piece.Details)
#pragma warning restore SNIP1022_ClassQuestion
        );

    private static BlobScope<T> UnfinishedDetailsScope<T>(IScope<TEntity> details) =>
        new(
#pragma warning disable SNIP1022_ClassQuestion
            entity => entity is UnfinishedBlob<IBlob<TEntity>> unfinished && details.CanRead(unfinished.Newest.Details()),
            entity => entity is UnfinishedBlob<IBlob<TEntity>> unfinished && details.CanWrite(unfinished.Newest.Details()),
            entity => entity is UnfinishedBlob<IBlob<TEntity>> unfinished && details.CanDelete(unfinished.Newest.Details())
#pragma warning restore SNIP1022_ClassQuestion
        );

    private sealed class UnfinishedScope<T>(IScope<TEntity> blobs)
        : ScopeEnvelope<T>(
#pragma warning disable SNIP1022_ClassQuestion
            entity => entity is UnfinishedBlob<TEntity> unfinished && blobs.CanRead(unfinished.Newest),
            entity => entity is UnfinishedBlob<TEntity> unfinished && blobs.CanWrite(unfinished.Newest),
            entity => entity is UnfinishedBlob<TEntity> unfinished && blobs.CanDelete(unfinished.Newest),
#pragma warning restore SNIP1022_ClassQuestion
            () => new None(typeof(T))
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
