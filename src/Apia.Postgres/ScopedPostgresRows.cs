using Apia.Memory.Scope;
using Marten;

namespace Apia.Postgres;

/// <summary>The rows of the entities within the scopes; all rows where no scope covers the entity or states a condition.</summary>
public sealed class ScopedPostgresRows<T>(IDocumentStore documents, IScopes scopes)
    : RowsEnvelope(parameters =>
        new ScopeNarrowing<T>(scopes)
            .Condition()
            .Match(
                entityInScope =>
                    new PostgresRows<T>(documents, entityInScope)
                        .Source(parameters),
                // A condition that includes everything would cost its translation, so all rows are read without one.
                _ =>
                    new AllPostgresRows<T>(documents)
                        .Source(parameters)
            )
    );
