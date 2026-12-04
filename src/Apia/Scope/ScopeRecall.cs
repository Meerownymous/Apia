using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Scope;

/// <summary>
/// What a memory gives back within the scopes in force for one filter value. A query's own
/// implementation runs against this recall, through the vaults of the entity types it named and those
/// alone, so the scope holds inside it. A backend override does not read through the vault and
/// therefore reads past the scope — see docs/adr/0001-backend-overrides-bypass-scopes.md. This is not
/// a complete boundary.
/// <para>
/// The overrides answering here are the ones handed to this recall; the wrapped recall keeps the ones
/// it was composed with to itself. Which overrides read past this scope is therefore a decision the
/// composition states: handing over the same collection keeps them answering inside the scope, and
/// handing over <see cref="EmptyOverrides"/> leaves every query to answer itself.
/// </para>
/// </summary>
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
