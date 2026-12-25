using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Marten;

namespace Apia.Postgres;

/// <summary>The rows in the given scopes that satisfy every condition.</summary>
// An entity without a scope, or with a scope that has no condition, is not limited.
public sealed class ScopedPostgresRows<T>(IDocumentStore documents, IScopes scopes, params ICondition<T>[] conditions)
    : RowsEnvelope(parameters =>
        new ScopeNarrowing<T>(scopes)
            .Condition()
            .Match(
                entityInScope => new PostgresRows<T>(documents, [entityInScope, .. conditions]),
                // A condition that includes everything would still have to be translated into SQL, so none is added.
                _ => new PostgresRows<T>(documents, conditions)
            ).Source(parameters)
    );
