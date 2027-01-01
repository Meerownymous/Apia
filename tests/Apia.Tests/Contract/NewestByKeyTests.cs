using Apia.Indexes;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Scope;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Ram;
using Apia.Test.Shared.Planting;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Apia.Tests.Query;
using Apia.Tests.Scoping;
using Apia.Tests.Storing;
using OneOf;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class NewestByKeyTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreTheNewestOfEachKey_WithoutAStart(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var evenLater = start.AddHours(2);
        var later = start.AddHours(1);
        var latest = start.AddHours(3);
        var memory = memories.Memory(new ReadingBlueprint());
        var (roof, cellar) = (Guid.NewGuid(), Guid.NewGuid());
        var newestOfRoof = new Reading(Guid.NewGuid(), roof, evenLater);
        var newestOfCellar = new Reading(Guid.NewGuid(), cellar, later);
        await new PlantableEntities<Reading>(
            newestOfRoof,
            newestOfCellar,
            new Reading(Guid.NewGuid(), roof, start),
            new Reading(Guid.NewGuid(), cellar, start),
            new Reading(Guid.NewGuid(), Guid.NewGuid(), latest)
        ).Plant(memory);

        Assert.Equal(
            [newestOfRoof, newestOfCellar],
            await memory.Aggregate(new NewestReadingsQuery(roof, cellar))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreAllAfterTheStart_AndTheNewestUntilThen(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var readings = Enumerable.Range(-3, 7)
            .Select(hour =>
                new Reading(
                    Guid.NewGuid(),
                    roof,
                    start.AddHours(hour)
                )
            ).ToArray();
        await new PlantableEntities<Reading>(readings)
            .Plant(memory);

        Assert.Equal(
            readings.Skip(3)
                .Reverse(),
            await memory.Aggregate(new NewestReadingsQuery(start, roof))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreTheSame_ForAStartWithAnotherOffset(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var earlier = start.AddHours(-1);
        var limaStart = start.ToOffset(TimeSpan.FromHours(-5));
        var tokyoStart = limaStart.ToOffset(TimeSpan.FromHours(9));
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var atStart = new Reading(Guid.NewGuid(), roof, limaStart);
        await new PlantableEntities<Reading>(atStart, new Reading(Guid.NewGuid(), roof, earlier))
            .Plant(memory);

        Assert.Equal(
            atStart,
            await memory.Aggregate(new NewestReadingsQuery(tokyoStart, roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_TellMomentsApart_ThatDifferByATick(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var fourTicksBefore = start.AddTicks(-4);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var readings = Enumerable.Range(-12, 25)
            .Select(tick =>
                new Reading(
                    Guid.NewGuid(),
                    roof,
                    start.AddTicks(tick)
                )
            ).ToArray();
        await new PlantableEntities<Reading>(readings)
            .Plant(memory);

        Assert.Equal(
            readings.Skip(8)
                .Reverse(),
            await memory.Aggregate(new NewestReadingsQuery(fourTicksBefore, roof))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreTheHighestId_AmongEqualMoments(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var readings = Enumerable.Range(0, 20)
            .Select(_ => new Reading(Guid.NewGuid(), roof, start))
            .ToArray();
        await new PlantableEntities<Reading>(readings)
            .Plant(memory);

        Assert.Equal(
            readings.MaxBy(reading => reading.ReadingId),
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_BeginWithTheLatestMoment_AndTheHighestIdAmongEqualOnes(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var memory = memories.Memory(new ReadingBlueprint());
        var sensors = Enumerable.Range(0, 3)
            .Select(_ => Guid.NewGuid())
            .ToArray();
        var readings = Enumerable.Range(0, 60)
            .Select(number =>
                new Reading(
                    Guid.NewGuid(),
                    sensors[number % 3],
                    start.AddTicks(1 + number % 4)
                )
            ).ToArray();
        await new PlantableEntities<Reading>(readings)
            .Plant(memory);

        Assert.Equal(
            readings.OrderByDescending(reading => reading.MeasuredAt)
                .ThenByDescending(reading => reading.ReadingId),
            await memory.Aggregate(new NewestReadingsQuery(start, sensors))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_HoldAnEntityOnce_WhenItsKeyIsAskedTwice(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var later = start.AddHours(1);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        await new PlantableEntities<Reading>(
            new Reading(Guid.NewGuid(), roof, start),
            new Reading(Guid.NewGuid(), roof, later)
        ).Plant(memory);

        Assert.Equal(
            2,
            await memory.Aggregate(new NewestReadingsQuery(start, roof, roof))
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreEmpty_WithoutAKey(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var memory = memories.Memory(new ReadingBlueprint());
        await new PlantableEntities<Reading>(new Reading(Guid.NewGuid(), Guid.NewGuid(), start))
            .Plant(memory);

        Assert.Empty(
            await memory.Aggregate(new NewestReadingsQuery(start))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreEmpty_ForAnUnknownKeyBeforeTheFirstCommit(ITheoryMemory memories) =>
        Assert.Empty(
            await memories.Memory(new ReadingBlueprint())
                .Aggregate(new NewestReadingsQuery(Guid.NewGuid()))
                .ToListAsync()
        );

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_HoldTheEarliestMoment_WhenTheStartIsTheEarliest(ITheoryMemory memories)
    {
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        await new PlantableEntities<Reading>(
            new Reading(Guid.NewGuid(), roof, DateTimeOffset.MinValue),
            new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch)
        ).Plant(memory);

        Assert.Equal(
            2,
            await memory.Aggregate(new NewestReadingsQuery(DateTimeOffset.MinValue, roof))
                .CountAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_HoldTheNewest_AtTheLatestMoment(ITheoryMemory memories)
    {
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var latest = new Reading(Guid.NewGuid(), roof, DateTimeOffset.MaxValue);
        await new PlantableEntities<Reading>(
            latest,
            new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch)
        ).Plant(memory);

        Assert.Equal(
            latest,
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreTheNewestOfEachText_WhenTheKeyIsAText(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var later = start.AddHours(1);
        var evenLater = start.AddHours(2);
        var memory = memories.Memory(new EntityBlueprint<Delivery>(delivery => delivery.DeliveryId));
        var newest = new Delivery(Guid.NewGuid(), "north", later);
        await new PlantableEntities<Delivery>(
            newest,
            new Delivery(Guid.NewGuid(), "north", start),
            new Delivery(Guid.NewGuid(), "south", evenLater)
        ).Plant(memory);

        Assert.Equal(
            newest,
            await memory.Aggregate(
                new NewestByKeyQuery<Delivery, string>(
                    delivery => delivery.District,
                    ["north", "west"],
                    delivery => delivery.DeliveredAt
                )
            ).SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_HoldWhatTheBranchSaved_BeforeItsCommit(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var later = start.AddHours(1);
        var evenLater = start.AddHours(2);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        await new PlantableEntities<Reading>(new Reading(Guid.NewGuid(), roof, start))
            .Plant(memory);
        var branch = memory.NewBranch();
        var staged = new Reading(Guid.NewGuid(), roof, later);
        await branch.Save(staged);
        await branch.Save(new Reading(Guid.NewGuid(), Guid.NewGuid(), evenLater));

        Assert.Equal(
            staged,
            await branch.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_LackWhatTheBranchDeleted_BeforeItsCommit(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var later = start.AddHours(1);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var older = new Reading(Guid.NewGuid(), roof, start);
        var newer = new Reading(Guid.NewGuid(), roof, later);
        await new PlantableEntities<Reading>(older, newer)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Delete<Reading>(newer.ReadingId);

        Assert.Equal(
            older,
            await branch.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_FollowAStagedChangeOfTheKey(ITheoryMemory memories)
    {
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var moved = new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Reading>(moved)
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Save(moved with { SensorId = Guid.NewGuid() });

        Assert.Empty(
            await branch.Aggregate(new NewestReadingsQuery(roof))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreTheHighestId_AmongStoredAndStagedOnes(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var readings = Enumerable.Range(0, 20)
            .Select(_ => new Reading(Guid.NewGuid(), roof, start))
            .ToArray();
        await new PlantableEntities<Reading>(readings[..10])
            .Plant(memory);
        var branch = memory.NewBranch();
        foreach (var reading in readings[10..])
            await branch.Save(reading);

        Assert.Equal(
            readings.MaxBy(reading => reading.ReadingId),
            await branch.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Commit_IsStale_WhenAnotherBranchSavedANewerOne(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var evenLater = start.AddHours(2);
        var later = start.AddHours(1);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        await new PlantableEntities<Reading>(new Reading(Guid.NewGuid(), roof, start))
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Aggregate(new NewestReadingsQuery(roof))
            .ToListAsync();
        await branch.Save(new Reading(Guid.NewGuid(), roof, evenLater));
        await new PlantableEntities<Reading>(new Reading(Guid.NewGuid(), roof, later))
            .Plant(memory);

        Assert.True(await branch.Commit() is { Value: Stale });
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Commit_Succeeds_WhenAnotherBranchSavedAnotherKey(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var evenLater = start.AddHours(2);
        var later = start.AddHours(1);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        await new PlantableEntities<Reading>(new Reading(Guid.NewGuid(), roof, start))
            .Plant(memory);
        var branch = memory.NewBranch();
        await branch.Aggregate(new NewestReadingsQuery(roof))
            .ToListAsync();
        await branch.Save(new Reading(Guid.NewGuid(), roof, evenLater));
        await new PlantableEntities<Reading>(new Reading(Guid.NewGuid(), Guid.NewGuid(), later))
            .Plant(memory);

        Assert.False(await branch.Commit() is { Value: Stale });
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Commit_Succeeds_WhenTheAnswerHeldAStagedEntity(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var later = start.AddHours(1);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var branch = memory.NewBranch();
        await branch.Save(new Reading(Guid.NewGuid(), roof, start));
        await branch.Aggregate(new NewestReadingsQuery(roof))
            .ToListAsync();
        await branch.Save(new Reading(Guid.NewGuid(), roof, later));

        Assert.False(await branch.Commit() is { Value: Stale });
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_StayWithinTheScope_ByItsCondition(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var later = start.AddHours(1);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var visible = new Reading(Guid.NewGuid(), roof, start);
        var hidden = new Reading(Guid.NewGuid(), roof, later);
        await new PlantableEntities<Reading>(visible, hidden)
            .Plant(memory);

        Assert.Equal(
            visible,
            await memory.Scoped(new EntityScopes<Reading>(reading => reading.ReadingId != hidden.ReadingId))
                .Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_StayWithinTheScope_WithoutACondition(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var later = start.AddHours(1);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var visible = new Reading(Guid.NewGuid(), roof, start);
        await new PlantableEntities<Reading>(
            visible,
            new Reading(Guid.NewGuid(), roof, later)
        ).Plant(memory);

        Assert.Equal(
            visible,
            await memory.Scoped(
                new EntityScopes<Reading>(
                    reading => reading.MeasuredAt == start,
                    () => new None(typeof(Reading))
                )
            ).Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreTheNewestOfEachText_WhenTheTextIsIndexed(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<Delivery>(
                delivery => delivery.DeliveryId,
                new EntityIndexes<Delivery>(delivery => delivery.District)
            )
        );
        var tickLater = DateTimeOffset.UnixEpoch.AddTicks(1);
        var newest = new Delivery(Guid.NewGuid(), "north", tickLater);
        await new PlantableEntities<Delivery>(newest, new Delivery(Guid.NewGuid(), "north", DateTimeOffset.UnixEpoch))
            .Plant(memory);

        Assert.Equal(
            newest,
            await memory.Aggregate(
                new NewestByKeyQuery<Delivery, string>(
                    delivery => delivery.District,
                    ["north", "west"],
                    delivery => delivery.DeliveredAt
                )
            ).SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_HoldStagedOnes_WhenTheScopesForbidEveryOtherKind(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var later = start.AddHours(5);
        var evenLater = start.AddHours(9);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var stored = new Reading(Guid.NewGuid(), roof, later);
        await new PlantableEntities<Reading>(stored)
            .Plant(memory);
        var branch = memory.Scoped(new JoinedScopes(new EntityScopes<Reading>(_ => true), new ForbiddingScopes()))
            .NewBranch();
        var newest = new Reading(Guid.NewGuid(), roof, evenLater);
        await branch.Save(stored with { MeasuredAt = start });
        await branch.Save(newest);

        Assert.Equal(
            newest,
            await branch.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_HoldBothSidesOfAStart_TicksBefore1970(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch.AddTicks(-9);
        var tickLater = start.AddTicks(1);
        var ticksEarlier = start.AddTicks(-11);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        await new PlantableEntities<Reading>(
            new Reading(Guid.NewGuid(), roof, tickLater),
            new Reading(Guid.NewGuid(), roof, ticksEarlier)
        ).Plant(memory);

        Assert.Equal(
            [tickLater, ticksEarlier],
            await memory.Aggregate(new NewestReadingsQuery(start, roof))
                .Select(reading => reading.MeasuredAt)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreTheNewestTick_WithinAMicrosecond(ITheoryMemory memories)
    {
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        await new PlantableEntities<Reading>(
            [
                .. new[] { 1, 4, 2 }
                    .Select(tick => DateTimeOffset.UnixEpoch.AddTicks(tick))
                    .Select(moment => new Reading(Guid.NewGuid(), roof, moment))
            ]
        ).Plant(memory);

        Assert.Equal(
            DateTimeOffset.UnixEpoch.AddTicks(4),
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .Select(reading => reading.MeasuredAt)
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_HoldTheOneBeforeTheStart_WhenALaterOneIsWithinItsMicrosecond(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch.AddTicks(12);
        var before = start.AddTicks(-9);
        var after = start.AddTicks(2);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        await new PlantableEntities<Reading>(
            new Reading(Guid.NewGuid(), roof, before),
            new Reading(Guid.NewGuid(), roof, after)
        ).Plant(memory);

        Assert.Equal(
            [after, before],
            await memory.Aggregate(new NewestReadingsQuery(start, roof))
                .Select(reading => reading.MeasuredAt)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_LackTheStoredOne_WhenTheBranchMovedItBeforeTheStart(ITheoryMemory memories)
    {
        var start = DateTimeOffset.UnixEpoch;
        var later = start.AddHours(1);
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var stored = new Reading(Guid.NewGuid(), roof, later);
        await new PlantableEntities<Reading>(stored)
            .Plant(memory);
        var branch = memory.NewBranch();
        var moved = stored with { MeasuredAt = start };
        await branch.Save(moved);

        Assert.Equal(
            [moved],
            await branch.Aggregate(new NewestReadingsQuery(start, roof))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreRight_ForAComputedMoment(ITheoryMemory memories)
    {
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var newest = new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Reading>(newest)
            .Plant(memory);

        Assert.Equal(
            newest,
            await memory.Aggregate(
                new NewestByKeyQuery<Reading, Guid>(
                    reading => reading.SensorId,
                    [roof],
                    reading => reading.MeasuredAt.AddHours(1)
                )
            ).SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreRight_ForAComputedKey(ITheoryMemory memories)
    {
        var memory = memories.Memory(new ReadingBlueprint());
        var roof = Guid.NewGuid();
        var newest = new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Reading>(newest)
            .Plant(memory);

        Assert.Equal(
            newest,
            await memory.Aggregate(
                new NewestByKeyQuery<Reading, Guid?>(
                    reading => reading.SensorId,
                    [roof],
                    reading => reading.MeasuredAt
                )
            ).SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreRight_ForAnEnumAsKey(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<Alarm>(
                alarm => alarm.AlarmId,
                new EntityIndexes<Alarm>(alarm => new { alarm.Level, alarm.RaisedAt })
            )
        );
        var newest = new Alarm(Guid.NewGuid(), AlarmLevel.High, DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Alarm>(newest)
            .Plant(memory);

        Assert.Equal(
            newest,
            await memory.Aggregate(
                new NewestByKeyQuery<Alarm, AlarmLevel>(
                    alarm => alarm.Level,
                    [AlarmLevel.High],
                    alarm => alarm.RaisedAt
                )
            ).SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreRight_ForAMomentWithItsOwnConverter(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<Shift>(
                shift => shift.ShiftId,
                new EntityIndexes<Shift>(shift => shift.WorkerId)
            )
        );
        var worker = Guid.NewGuid();
        var newest = new Shift(Guid.NewGuid(), worker, DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Shift>(newest)
            .Plant(memory);

        Assert.Equal(
            newest,
            await memory.Aggregate(
                new NewestByKeyQuery<Shift, Guid>(
                    shift => shift.WorkerId,
                    [worker],
                    shift => shift.BeganAt
                )
            ).SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreThoseOfRam_ForRandomReadingsAndBranches(ITheoryMemory memories)
    {
        var memory = memories.Memory(new ReadingBlueprint());
        var ram = new RamMemory(new ReadingBlueprint());
        var seeds = Enumerable.Range(1, 8)
            .ToAsyncEnumerable();
        var answersOfRam = await seeds.SelectMany(seed => new RandomNewestReadings(seed, ram))
            .ToListAsync();

        Assert.Equal(
            answersOfRam,
            await seeds.SelectMany(seed => new RandomNewestReadings(seed, memory))
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_StayWithinTheScope_ByAConditionOutsideTheLanguage(ITheoryMemory memories)
    {
        var nextYear = DateTimeOffset.UnixEpoch.AddYears(1);
        var memory = memories.Memory(
            new EntityBlueprint<Reading>(
                reading => reading.ReadingId,
                new EntityIndexes<Reading>(reading => reading.SensorId)
            ).AllowingUnwarpedFiltering()
        );
        var roof = Guid.NewGuid();
        var visible = new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Reading>(visible, new Reading(Guid.NewGuid(), roof, nextYear))
            .Plant(memory);

        Assert.Equal(
            visible,
            await memory.Scoped(new EntityScopes<Reading>(reading => reading.MeasuredAt.Year == 1970))
                .Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_AreRight_ForATextAsKeyThatPostgresCannotStore(ITheoryMemory memories)
    {
        var memory = memories.Memory(
            new EntityBlueprint<Delivery>(
                delivery => delivery.DeliveryId,
                new EntityIndexes<Delivery>(delivery => delivery.District)
            ).AllowingUnwarpedFiltering()
        );
        var newest = new Delivery(Guid.NewGuid(), "north", DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Delivery>(newest)
            .Plant(memory);

        Assert.Equal(
            newest,
            await memory.Aggregate(
                new NewestByKeyQuery<Delivery, string>(
                    delivery => delivery.District,
                    ["north", "\0"],
                    delivery => delivery.DeliveredAt
                )
            ).SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_LackWhatAFeatureHides_ByACondition(ITheoryMemory memories)
    {
        var later = DateTimeOffset.UnixEpoch.AddHours(1);
        var memory = memories.Memory(
            new EntityBlueprint<Reading>(
                reading => reading.ReadingId,
                new EntityIndexes<Reading>(reading => reading.SensorId),
                new ValueHidingFeature("MeasuredAt", later)
            )
        );
        var roof = Guid.NewGuid();
        var shown = new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Reading>(shown, new Reading(Guid.NewGuid(), roof, later))
            .Plant(memory);

        Assert.Equal(
            shown,
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Results_LackWhatAFeatureHides_OnceItIsRead(ITheoryMemory memories)
    {
        var later = DateTimeOffset.UnixEpoch.AddHours(1);
        var memory = memories.Memory(
            new EntityBlueprint<Reading>(
                reading => reading.ReadingId,
                new EntityIndexes<Reading>(reading => reading.SensorId),
                new ReadValueHidingFeature("MeasuredAt", later)
            )
        );
        var roof = Guid.NewGuid();
        var shown = new Reading(Guid.NewGuid(), roof, DateTimeOffset.UnixEpoch);
        await new PlantableEntities<Reading>(shown, new Reading(Guid.NewGuid(), roof, later))
            .Plant(memory);

        Assert.Equal(
            shown,
            await memory.Aggregate(new NewestReadingsQuery(roof))
                .SingleAsync()
        );
    }
}
