using Apia.Memory.Entities;
using Marten;

// Marten accepts only notnull types. The warning is turned off here, so the library above does not need this
// constraint.
#pragma warning disable CS8714
namespace Apia.Postgres;

/// <summary>The rows of the entities that satisfy every condition.</summary>
// A condition outside the condition language is refused.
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
