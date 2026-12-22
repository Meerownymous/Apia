using Marten;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>The rows of all entities that a memory reads, without the soft deleted ones and those of other tenants.</summary>
public sealed class AllPostgresRows<T>(IDocumentStore documents)
    : RowsEnvelope(
        new QueryRows<T>(documents, entities => entities)
    );
