using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Marten;

namespace Apia.Postgres;

/// <summary>Rows within the scopes that meet every condition.</summary>
// If an entity has no scope, or its scope has no condition, its rows are not limited.
public sealed class ScopedPostgresRows<T>(IDocumentStore documents, IScopes scopes, params ICondition<T>[] conditions)
    : RowsEnvelope(parameters =>
        new ScopeNarrowing<T>(scopes)
            .Condition()
            .Match(
                entityInScope => new PostgresRows<T>(documents, [entityInScope, .. conditions]),
                _ => new PostgresRows<T>(documents, conditions)
            ).Source(parameters)
    );
