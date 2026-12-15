using Apia.Memory.Blobs;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// The given scopes combined with the rule for one more entity, which holds as well for every blob of that entity by
/// its details where the given scopes hold no rule of their own for those blobs.
/// </summary>
public sealed class ScopesWith<TEntity>(IScopes inner, IScope<TEntity> scope)
    : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() =>
        scope is IScope<T> given
            ? OneOf<IScope<T>, None>.FromT0(given)
            : typeof(T).IsAssignableTo(typeof(IBlob<TEntity>)) && inner.Scope<T>() is { Value: None }
                ? OneOf<IScope<T>, None>.FromT0(
                    new BlobScope<TEntity, T>(scope)
                )
                : inner.Scope<T>();
}
