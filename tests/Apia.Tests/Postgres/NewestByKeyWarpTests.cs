using System.Text.Json;
using Apia.Indexes;
using Apia.Memory.Blueprint;
using Apia.Identity;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Planting;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Marten;
using Npgsql;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class NewestByKeyWarpTests
{
    [SkippableFact]
    public async Task Results_ReadNoOlderEntity_ThanTheyHold()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(connection, schema, new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var later = DateTimeOffset.UnixEpoch.AddHours(1);
        var newest = new Reading(Guid.NewGuid(), roof, later);
        await new PlantableEntities<Reading>(newest, new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch))
            .Plant(memory);
        await new ReadingDamage(connection, schema, DateTimeOffset.UnixEpoch)
            .Happen();

        Assert.Equal(
            newest,
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableFact]
    public async Task Results_ReadNoOlderEntity_WithinAScope()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(connection, schema, new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var later = DateTimeOffset.UnixEpoch.AddHours(1);
        var newest = new Reading(Guid.NewGuid(), roof, later);
        await new PlantableEntities<Reading>(newest, new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch))
            .Plant(memory);
        await new ReadingDamage(connection, schema, DateTimeOffset.UnixEpoch)
            .Happen();

        Assert.Equal(
            newest,
            await memory.Scoped(new EntityScopes<Reading>(reading => reading.SensorId == roof))
                .Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableFact]
    public async Task Results_ReadNoOlderEntity_OfASeldomWrittenKind()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            connection,
            schema,
            new EntityBlueprint<Reading>(
                reading => reading.ReadingId,
                new EntityIndexes<Reading>(reading => reading.SensorId),
                new SeldomWrittenFeature()
            )
        );
        var roof = Guid.NewGuid();
        var later = DateTimeOffset.UnixEpoch.AddHours(1);
        var newest = new Reading(Guid.NewGuid(), roof, later);
        await new PlantableEntities<Reading>(newest, new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch))
            .Plant(memory);
        await new ReadingDamage(connection, schema, DateTimeOffset.UnixEpoch)
            .Happen();

        Assert.Equal(
            newest,
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableFact]
    public async Task Results_AskTheQuery_WithoutAnIndexOfTheKey()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            connection,
            schema,
            new EntityBlueprint<Reading>(reading => reading.ReadingId)
        );
        var roof = Guid.NewGuid();
        var later = DateTimeOffset.UnixEpoch.AddHours(1);
        await new PlantableEntities<Reading>(
            new Reading(Guid.NewGuid(), roof, later),
            new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch)
        ).Plant(memory);
        await new ReadingDamage(connection, schema, DateTimeOffset.UnixEpoch)
            .Happen();

        await Assert.ThrowsAnyAsync<JsonException>(async () =>
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .ToListAsync()
        );
    }

    [SkippableFact]
    public async Task Results_AskAnAddedStore_InsteadOfTheTable()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(
            connection,
            schema,
            _ => new EmptyWarps(),
            new AsChangeStagingStores<IDocumentSession, Reading>(session =>
                new PostgresStore<Reading>(
                    session,
                    new AsIdentity<Reading>(reading => reading.ReadingId)
                )
            ),
            new ReadingBlueprint()
        );
        var roof = Guid.NewGuid();
        var later = DateTimeOffset.UnixEpoch.AddHours(1);
        await new PlantableEntities<Reading>(
            new Reading(Guid.NewGuid(), roof, later),
            new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch)
        ).Plant(memory);
        await new ReadingDamage(connection, schema, DateTimeOffset.UnixEpoch)
            .Happen();

        await Assert.ThrowsAnyAsync<JsonException>(async () =>
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .ToListAsync()
        );
    }

    [SkippableFact]
    public async Task Results_ReadNoOlderEntity_InABranchThatStagedAnotherKind()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(connection, schema, new ReadingBlueprint(), new ExampleBlueprint());
        var roof = Guid.NewGuid();
        var later = DateTimeOffset.UnixEpoch.AddHours(1);
        var newest = new Reading(Guid.NewGuid(), roof, later);
        await new PlantableEntities<Reading>(newest, new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch))
            .Plant(memory);
        await new ReadingDamage(connection, schema, DateTimeOffset.UnixEpoch)
            .Happen();
        var branch = memory.NewBranch();
        await branch.Save(new User(Guid.NewGuid(), "staged"));

        Assert.Equal(
            newest,
            await branch.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableFact]
    public async Task Results_AreEmpty_ThroughRecallDocumentsThatOnlyRead_BeforeAnyTableStands()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        Action<StoreOptions> sensorsIndexed = options =>
            options.Schema.For<Reading>()
                .Identity(reading => reading.ReadingId)
                .Index(reading => reading.SensorId);

        Assert.Empty(
            await new ExamplePostgresMemory(
                new ExampleDocumentStore(
                    new NpgsqlConnectionStringBuilder(connection)
                    {
                        Options = "-c default_transaction_read_only=on"
                    }.ConnectionString,
                    schema,
                    sensorsIndexed
                ),
                new ExampleDocumentStore(connection, schema, sensorsIndexed),
                new ReadingBlueprint()
            ).Aggregate(new NewestReadingsQuery(Guid.NewGuid()))
                .ToListAsync()
        );
    }

    [SkippableFact]
    public async Task Results_AreRight_WhenTheDocumentStoreConvertsEveryMoment()
    {
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new ExamplePostgresMemory(
            new ExampleDocumentStore(
                new PostgresServer()
                    .ConnectionString(),
                schema,
                options =>
                {
                    options.UseSystemTextJsonForSerialization(configure: json =>
                        json.Converters.Add(new WholeSecondsConverter())
                    );
                    options.Schema.For<Reading>()
                        .Identity(reading => reading.ReadingId)
                        .Index(reading => reading.SensorId);
                }
            ),
            new ReadingBlueprint()
        );
        var roof = Guid.NewGuid();
        var newest = new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Reading>(newest)
            .Plant(memory);

        Assert.Equal(
            newest,
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }
}
