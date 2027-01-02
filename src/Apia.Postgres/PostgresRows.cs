using Apia.Memory.Entities;
using Marten;

namespace Apia.Postgres;

/// <summary>Rows of the entities that meet every condition.</summary>
// Throws InvalidOperationException if a condition is outside the condition language.
public sealed class PostgresRows<T>(IDocumentStore documents, params ICondition<T>[] conditions)
    : RowsEnvelope(
        new QueryRows<T>(
            documents,
            entities =>
                conditions.Aggregate(
                    entities,
                    (narrowedEntities, condition) =>
                        narrowedEntities.Where(
                            new NullComparingCondition<T>(
                                new EnumComparingCondition<T>(
                                    new LanguageVerifyingCondition<T>(
                                        new ValueResolvingCondition<T>(condition.Statement())
                                            .Statement()
                                    ).Statement()
                                ).Statement()
                            ).Statement()
                        )
                )
        )
    );
