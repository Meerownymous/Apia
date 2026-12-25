using System.Text.Json;
using Apia.Memory.Store;
using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

/// <summary>How a row that a Postgres store overwrites agrees with the one that Marten writes.</summary>
public sealed class PostgresRowAgreementTests
{
    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Write_LeavesWhatIsMissingEmpty_AsMartenWritesIt(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Booking>()
                    .Identity(booking => booking.BookingId)
                    .Duplicate(booking => booking.Seats)
                    .Duplicate(booking => booking.Distance)
                    .Duplicate(booking => booking.Price)
                    .Duplicate(booking => booking.IsPaid)
                    .Duplicate(booking => booking.GuestId)
                    .Duplicate(booking => booking.Until)
                    .Duplicate(booking => booking.Remark)
        );
        var changed = Enumerable.Range(0, savedCount)
            .Select(_ => new Booking(Guid.NewGuid()))
            .ToArray();
        await using var overwriting = documents.LightweightSession();
        overwriting.Store(
            changed.Select(entity => entity with
            {
                Seats = 2,
                Distance = 3_000_000_000,
                Price = 4.50m,
                IsPaid = true,
                GuestId = Guid.NewGuid(),
                Until = new DateOnly(2026, 1, 1),
                Remark = "by the window"
            }).ToArray()
        );
        await overwriting.SaveChangesAsync();
        await new PostgresStore<Booking>(overwriting, new BookingIdentity())
            .Write(
                changed,
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await overwriting.SaveChangesAsync();
        var overwritten = await new StoredRows<Booking>(overwriting)
            .ToArrayAsync();
        await using var storing = documents.LightweightSession();
        storing.HardDeleteWhere<Booking>(_ => true);
        await storing.SaveChangesAsync();
        storing.Store(changed);
        await storing.SaveChangesAsync();

        Assert.Equal(
            await new StoredRows<Booking>(storing)
                .ToArrayAsync(),
            overwritten
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Write_FillsWhatWasMissing_AsMartenWritesIt(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Booking>()
                    .Identity(booking => booking.BookingId)
                    .Duplicate(booking => booking.Seats)
                    .Duplicate(booking => booking.Distance)
                    .Duplicate(booking => booking.Price)
                    .Duplicate(booking => booking.IsPaid)
                    .Duplicate(booking => booking.GuestId)
                    .Duplicate(booking => booking.Until)
                    .Duplicate(booking => booking.Remark)
        );
        var changed = Enumerable.Range(0, savedCount)
            .Select(_ => new Booking(Guid.NewGuid())
            {
                Seats = 2,
                Distance = 3_000_000_000,
                Price = 4.50m,
                IsPaid = true,
                GuestId = Guid.NewGuid(),
                Until = new DateOnly(2026, 1, 1),
                Remark = "by the window"
            }).ToArray();
        await using var overwriting = documents.LightweightSession();
        overwriting.Store(
            changed.Select(entity => new Booking(entity.BookingId))
                .ToArray()
        );
        await overwriting.SaveChangesAsync();
        await new PostgresStore<Booking>(overwriting, new BookingIdentity())
            .Write(
                changed,
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await overwriting.SaveChangesAsync();
        var overwritten = await new StoredRows<Booking>(overwriting)
            .ToArrayAsync();
        await using var storing = documents.LightweightSession();
        storing.HardDeleteWhere<Booking>(_ => true);
        await storing.SaveChangesAsync();
        storing.Store(changed);
        await storing.SaveChangesAsync();

        Assert.Equal(
            await new StoredRows<Booking>(storing)
                .ToArrayAsync(),
            overwritten
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Write_KeepsARowInItsPartition_AsMartenWritesIt(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Post>()
                    .PartitionOn(
                        post => post.AuthorId,
                        partitions =>
                            partitions.ByHash("first", "second")
                    )
        );
        var changed = Enumerable.Range(0, savedCount)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToArray();
        await using var overwriting = documents.LightweightSession();
        overwriting.Store(
            changed.Select(entity => entity with { Content = "old" })
                .ToArray()
        );
        await overwriting.SaveChangesAsync();
        await new PostgresStore<Post>(overwriting, new PostIdentity())
            .Write(
                changed,
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await overwriting.SaveChangesAsync();
        var overwritten = await new StoredRows<Post>(overwriting)
            .ToArrayAsync();
        await using var storing = documents.LightweightSession();
        storing.HardDeleteWhere<Post>(_ => true);
        await storing.SaveChangesAsync();
        storing.Store(changed);
        await storing.SaveChangesAsync();

        Assert.Equal(
            await new StoredRows<Post>(storing)
                .ToArrayAsync(),
            overwritten
        );
    }

    [SkippableTheory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Write_FillsAColumn_AsMartenWritesIt_WhereTheDocumentNamesItsMemberOtherwise(int savedCount)
    {
        using var documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
            {
                options.Schema.For<Post>()
                    .Duplicate(post => post.AuthorId);
                // Marten looks for the member under the name it has in .NET.
                options.UseSystemTextJsonForSerialization(configure: json => json.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);
            }
        );
        var changed = Enumerable.Range(0, savedCount)
            .Select(index => new Post(Guid.NewGuid(), Guid.NewGuid(), $"post-{index}", index, DateTime.UnixEpoch))
            .ToArray();
        await using var overwriting = documents.LightweightSession();
        overwriting.Store(
            changed.Select(entity => entity with { AuthorId = Guid.NewGuid() })
                .ToArray()
        );
        await overwriting.SaveChangesAsync();
        await new PostgresStore<Post>(overwriting, new PostIdentity())
            .Write(
                changed,
                [],
                new Reads(new Dictionary<Guid, Guid>(), [])
            );
        await overwriting.SaveChangesAsync();
        var overwritten = await new StoredRows<Post>(overwriting)
            .ToArrayAsync();
        await using var storing = documents.LightweightSession();
        storing.HardDeleteWhere<Post>(_ => true);
        await storing.SaveChangesAsync();
        storing.Store(changed);
        await storing.SaveChangesAsync();

        Assert.Equal(
            await new StoredRows<Post>(storing)
                .ToArrayAsync(),
            overwritten
        );
    }
}
