using Apia.Postgres;
using Apia.Test.Shared.Databases;
using Apia.Tests.Entities;
using Marten;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class BeginsAnIndexTests
{
    [SkippableTheory]
    [InlineData(nameof(Reading.SensorId), true)]
    [InlineData(nameof(Reading.MeasuredAt), false)]
    public void Holds_OnlyForTheFirstMember_OfAnIndexOfTwo(string name, bool begins)
    {
        using IDocumentStore documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Reading>()
                    .Identity(reading => reading.ReadingId)
                    .Index(reading => new { reading.SensorId, reading.MeasuredAt })
        );

        Assert.Equal(
            begins,
            new BeginsAnIndex(
                documents.Options.FindOrResolveDocumentType(typeof(Reading)),
                typeof(Reading).GetMember(name)
                    .Single()
            ).Holds()
        );
    }

    [SkippableFact]
    public void Fails_ForAnIndexOfSomeRows()
    {
        using IDocumentStore documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Reading>()
                    .Identity(reading => reading.ReadingId)
                    .Index(
                        reading => reading.SensorId,
                        index => index.Predicate = "(data ->> 'SensorId') is null"
                    )
        );

        Assert.False(
            new BeginsAnIndex(
                documents.Options.FindOrResolveDocumentType(typeof(Reading)),
                typeof(Reading).GetMember(nameof(Reading.SensorId))
                    .Single()
            ).Holds()
        );
    }

    [SkippableFact]
    public void Holds_ForAnIndexOfADuplicatedColumn()
    {
        using IDocumentStore documents = new ExampleDocumentStore(
            new PostgresServer(),
            options =>
                options.Schema.For<Reading>()
                    .Identity(reading => reading.ReadingId)
                    .Duplicate(reading => reading.SensorId)
        );

        Assert.True(
            new BeginsAnIndex(
                documents.Options.FindOrResolveDocumentType(typeof(Reading)),
                typeof(Reading).GetMember(nameof(Reading.SensorId))
                    .Single()
            ).Holds()
        );
    }
}
