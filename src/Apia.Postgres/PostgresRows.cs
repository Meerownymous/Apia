using Apia.Memory.Entities;
using Marten;

// Marten demands notnull types; the warning stops at this border so the library above stays free of the constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>The rows of the entities that meet all given conditions; one outside the condition language is refused.</summary>
public sealed class PostgresRows<T>(IDocumentStore documents, params ICondition<T>[] conditions)
    : RowsEnvelope(
        new QueryRows<T>(
            documents,
            entities =>
                conditions.Aggregate(
                    entities,
                    (narrowedEntities, condition) =>
                        narrowedEntities.Where(
                            new EnumComparingCondition<T>(
                                new LanguageVerifyingCondition<T>(
                                    new ValueResolvingCondition<T>(
                                        condition.Statement()
                                    ).Statement()
                                ).Statement()
                            ).Statement()
                        )
                )
        )
    );
