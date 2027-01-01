using System.Linq.Expressions;
using Apia.Memory.Entities;
using Apia.Memory.Scope;

namespace Apia.Postgres;

/// <summary>Whether the conditions and the scope of the entity stay within the condition language.</summary>
public sealed class AreInLanguage<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions, IScopes scopes)
    : FactEnvelope(() =>
        conditions
            .Append(
                new IsInScope<T>(scopes)
                    .Statement()
            ).All(condition =>
                new IsInLanguage<T>(
                    new ValueResolvingCondition<T>(condition)
                        .Statement()
                ).Holds()
            )
    );
