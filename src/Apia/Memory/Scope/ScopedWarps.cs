using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>
/// Those of the given warps that bypass none of the scopes, as far as the scopes can test what they return, each handed
/// the condition of the scopes.
/// </summary>
public sealed class ScopedWarps(IWarps inner, IScopes scopes) : IWarps
{
    private readonly Lazy<IWarps> warpsWithin = new(() => inner.Within(scopes));

    public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, ICondition<T> condition) =>
        TestsResults<T>()
            ? warpsWithin.Value.Results(
                query,
                recall,
                new IsInScope<T>(scopes)
            )
                .Match(
                    results =>
                        OneOf<IAsyncEnumerable<T>, None>.FromT0(
                            Included(results)
                        ),
                    none => none
                )
            : new None(query.GetType());

    public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall) =>
        warpsWithin.Value.Result(query, recall);

    public IWarps Within(IScopes furtherScopes) =>
        new ScopedWarps(
            inner.Within(furtherScopes),
            scopes
        );

    /// <summary>Whether the scope of the results states its condition, as it does where there is none.</summary>
    private bool TestsResults<T>() =>
        scopes.Scope<T>()
            .Match(
                scope =>
                    scope.Condition()
                        .Match(_ => true, _ => false),
                _ => true
            );

    /// <summary>The results their scope includes, all of them where no scope covers it.</summary>
    private IAsyncEnumerable<T> Included<T>(IAsyncEnumerable<T> results) =>
        scopes.Scope<T>()
            .Match(
                scope => results.Where(result => scope.Includes(result)),
                _ => results
            );
}
