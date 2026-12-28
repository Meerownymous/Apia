using Apia.Postgres;
using Apia.Tests.Entities;
using Marten;
using Marten.Schema;
using Xunit;

namespace Apia.Tests.Postgres;

public sealed class CompiledColumnValuesTests
{
    [Fact]
    public void Values_GivesTheMemberOfEachEntity() =>
        Assert.Equal(
            new int?[] { 90, 120 },
            new CompiledColumnValues()
                .Values(
                    new DocumentMapping(typeof(Film), new StoreOptions())
                        .DuplicateField(
                            [
                                .. typeof(Film).GetMember(nameof(Film.Minutes))
                            ]
                        ),
                    [new Film(Guid.NewGuid(), 90), new Film(Guid.NewGuid(), 120)]
                )
        );

    [Fact]
    public void Values_GivesTheMemberOfAMember() =>
        Assert.Equal(
            new int?[] { 90 },
            new CompiledColumnValues()
                .Values(
                    new DocumentMapping(typeof(Draft<Film>), new StoreOptions())
                        .DuplicateField(
                            [
                                .. typeof(Draft<Film>).GetMember(nameof(Draft<Film>.Entity)),
                                .. typeof(Film).GetMember(nameof(Film.Minutes))
                            ]
                        ),
                    [
                        new Draft<Film>(
                            Guid.NewGuid(),
                            new Film(Guid.NewGuid(), 90)
                        )
                    ]
                )
        );

    [Fact]
    public void Values_GivesTheDefaultOfTheMember_WhereTheClassLacksIt() =>
        Assert.Equal(
            new int?[] { 0 },
            new CompiledColumnValues()
                .Values(
                    new DocumentMapping(typeof(Medium), new StoreOptions())
                        .DuplicateField(
                            [
                                .. typeof(Film).GetMember(nameof(Film.Minutes))
                            ]
                        ),
                    [new Photo(Guid.NewGuid())]
                )
        );

    [Fact]
    public void Values_GivesNoValue_WhereTheClassLacksTheTextMember() =>
        Assert.Equal(
            new string[1],
            new CompiledColumnValues()
                .Values(
                    new DocumentMapping(typeof(Medium), new StoreOptions())
                        .DuplicateField(
                            [
                                .. typeof(Reel).GetMember(nameof(Reel.Minutes))
                            ]
                        ),
                    [new Photo(Guid.NewGuid())]
                )
        );

    [Fact]
    public void Values_GivesNoValue_WhereTheClassLacksTheHolderOfTheMember() =>
        Assert.Equal(
            new int?[1],
            new CompiledColumnValues()
                .Values(
                    new DocumentMapping(typeof(Medium), new StoreOptions())
                        .DuplicateField(
                            [
                                .. typeof(Draft<Film>).GetMember(nameof(Draft<Film>.Entity)),
                                .. typeof(Film).GetMember(nameof(Film.Minutes))
                            ]
                        ),
                    [new Photo(Guid.NewGuid())]
                )
        );

    [Fact]
    public void Values_GivesNoValue_WhereTheMemberHasNone() =>
        Assert.Equal(
            new int?[1],
            new CompiledColumnValues()
                .Values(
                    new DocumentMapping(typeof(Booking), new StoreOptions())
                        .DuplicateField(
                            [
                                .. typeof(Booking).GetMember(nameof(Booking.Seats))
                            ]
                        ),
                    [new Booking(Guid.NewGuid())]
                )
        );

    [Fact]
    public void Values_GivesTheMembersOfOtherEntities_WhenAskedAgain()
    {
        var minutes = new DocumentMapping(typeof(Film), new StoreOptions())
            .DuplicateField(
                [
                    .. typeof(Film).GetMember(nameof(Film.Minutes))
                ]
            );
        var columnValues = new CompiledColumnValues();
        columnValues.Values(minutes, [new Film(Guid.NewGuid(), 90)]);

        Assert.Equal(
            new int?[] { 120 },
            columnValues.Values(minutes, [new Film(Guid.NewGuid(), 120)])
        );
    }

    [Fact]
    public void Values_GivesTheMemberOfEachOfManyEntities() =>
        Assert.Equal(
            Enumerable.Range(0, 3000)
                .Select(minutes => (int?)minutes),
            new CompiledColumnValues()
                .Values(
                    new DocumentMapping(typeof(Film), new StoreOptions())
                        .DuplicateField(
                            [
                                .. typeof(Film).GetMember(nameof(Film.Minutes))
                            ]
                        ),
                    [
                        .. Enumerable.Range(0, 3000)
                            .Select(minutes => new Film(Guid.NewGuid(), minutes))
                    ]
                ).Cast<int?>()
        );
}
