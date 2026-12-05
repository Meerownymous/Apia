using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Scope;

/// <summary>What a memory gives back within the scopes for one filter value, answering with the overrides handed to it, which read past the scope.</summary>
public sealed class ScopeRecall<TFilter>(
    IRecall inner,
    IOverrides overrides,
    IScopes<TFilter> scopes,
    TFilter filter)
    : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query)
        => overrides.Results(query, this).Match(
            results => results,
            _ => query.Results(new DeclaredRecall(this, query.GetType(), query.ReadTypes())));

    public Task<T> Projection<T>(IProjectionQuery<T> query)
        => overrides.Result(query, this).Match(
            result => result,
            _ => query.Result(new DeclaredRecall(this, query.GetType(), query.ReadTypes())));

    public IVault<T> Vault<T>()
        => scopes.Scope<T>().Match<IVault<T>>(
            scope => new ScopedVault<T, TFilter>(inner.Vault<T>(), scope, filter),
            _ => inner.Vault<T>());
}
