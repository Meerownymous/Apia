using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// The rows within the scopes that meet all given conditions; no scope narrows them where none covers the entity or
/// states a condition.
/// </summary>
public sealed class ScopedPostgresRows<T>(IDocumentStore documents, IScopes scopes, params ICondition<T>[] conditions)
    : RowsEnvelope(parameters =>
        new ScopeNarrowing<T>(scopes)
            .Condition()
            .Match(
                entityInScope => new PostgresRows<T>(documents, [entityInScope, .. conditions]),
                // A condition that includes everything would cost its translation, so the scope adds none.
                _ => new PostgresRows<T>(documents, conditions)
            ).Source(parameters)
    );
