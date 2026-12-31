using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class NewestByKeyRowsTests
{
    [SkippableFact]
    public async Task Source_IsReadByTheIndexOfKeyAndMoment()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var stores = new List<IDocumentStore>();
        var memory = new PostgresMemory(
            connection,
            $"apia_{Guid.NewGuid():N}",
            documents =>
            {
                stores.Add(documents);
                return new EmptyWarps();
            },
            new ReadingBlueprint()
        );
        await new Seeds<Reading>(new Reading(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch))
            .Plant(memory);
        await memory.Aggregate(new NewestReadingsQuery(Guid.NewGuid()))
            .ToListAsync();
        var statement = new NpgsqlCommand();
        statement.CommandText =
            "select * from "
            + await new NewestByKeyRows<Reading>(
                new PostgresRows<Reading>(stores[0]),
                stores[0]
                    .Options.FindOrResolveDocumentType(typeof(Reading)),
                new NewestByKeyTerms<Reading>(
                    reading => reading.SensorId,
                    new[] { Guid.NewGuid() },
                    _ => true,
                    reading => reading.MeasuredAt,
                    DateTimeOffset.UnixEpoch
                ),
                []
            ).Source(statement.Parameters)
            + " newest";

        Assert.Equal(
            2,
            new StatementPlan(connection, statement)
                .Count(step =>
                    step.Contains("Index Cond") && step.Contains("asked_key") && step.Contains("'MeasuredAt'")
                )
        );
    }
}
