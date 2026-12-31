using System.Text.Json;
using Apia.Memory.Blueprint;
using Apia.Identity;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Query;
using Apia.Test.Shared.Databases;
using Apia.Test.Shared.Seeding;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Marten;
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
        await new Seeds<Reading>(newest, new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch))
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
    public async Task Results_ReadNoOlderEntity_InABranchThatStagedAnother()
    {
        var connection = new PostgresServer()
            .ConnectionString();
        var schema = $"apia_{Guid.NewGuid():N}";
        var memory = new PostgresMemory(connection, schema, new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var later = DateTimeOffset.UnixEpoch.AddHours(1);
        var newest = new Reading(Guid.NewGuid(), roof, later);
        await new Seeds<Reading>(newest, new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch))
            .Plant(memory);
        await new ReadingDamage(connection, schema, DateTimeOffset.UnixEpoch)
            .Happen();
        var branch = memory.NewBranch();
        await branch.Save(new Reading(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch));

        Assert.Equal(
            newest,
            await branch.Aggregate(new NewestReadingsQuery(roof))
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
        await new Seeds<Reading>(newest, new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch))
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
        await new Seeds<Reading>(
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
        await new Seeds<Reading>(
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
}
