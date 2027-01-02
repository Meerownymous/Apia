using System.Linq.Expressions;
using Apia.Memory.Blueprint;
using Apia.Memory.Entities;
using Apia.Test.Shared;
using Apia.Test.Shared.Theories;
using Apia.Tests.Entities;
using Apia.Tests.Identity;
using Xunit;

namespace Apia.Tests.Contract;

public sealed class MissingValueTests
{
    [SkippableTheory]
    [ClassData(typeof(TheoryMemoryBundle))]
    public async Task Entities_Matching_AnswersLikeCSharp_WhenTheComparedValueIsMissing(ITheoryMemory memories)
    {
        var me = Guid.NewGuid();
        var nobody = new Guid?();
        var guests = new HashSet<Guid?> { me };
        var guestsOrNone = new HashSet<Guid?> { me, nobody };
        var ids = new[] { nobody, me, Guid.NewGuid() };
        var bookings = ids.SelectMany(guest =>
            ids.Select((canceller, place) =>
                new Booking(Guid.NewGuid())
                {
                    GuestId = guest,
                    CancelledBy = canceller,
                    Seats = place == 0 ? new int?() : place,
                    Distance = guest == me ? 1 : new long?(),
                    Remark = guest == me ? "late" : default
                }
            )
        ).ToList();
        var conditions = new Expression<Func<Booking, bool>>[]
        {
            booking => booking.CancelledBy != me,
            booking => me != booking.CancelledBy,
            booking => !(booking.CancelledBy == me),
            booking => !(booking.CancelledBy != me),
            booking => booking.CancelledBy != nobody,
            booking => !(booking.CancelledBy != nobody),
            booking => booking.Remark != "late",
            booking => !(booking.Seats > 1),
            booking => !(booking.Seats <= 1),
            booking => booking.GuestId == booking.CancelledBy,
            booking => booking.GuestId != booking.CancelledBy,
            booking => !(booking.GuestId == booking.CancelledBy),
            booking => booking.Seats == booking.Distance,
            booking => booking.Seats != booking.Distance,
            booking => !(booking.Seats < booking.Distance),
            booking => booking.CancelledBy != me && booking.Seats != 1,
            booking => booking.CancelledBy != me || booking.Seats == 1,
            booking => !(booking.CancelledBy == me && !(booking.Remark == "late" || booking.Seats > 1)),
            booking => !guests.Contains(booking.CancelledBy),
            booking => guestsOrNone.Contains(booking.CancelledBy),
            booking => !guestsOrNone.Contains(booking.CancelledBy)
        };
        var memory = memories.Memory(new EntityBlueprint<Booking>(new BookingIdentity()));
        var branch = memory.NewBranch();
        foreach (var booking in bookings)
            await branch.Save(booking);
        await AssertBranch.Commits(() => branch.Commit());

        Assert.Equal(
            conditions.Select(condition =>
                bookings.Where(condition.Compile())
                    .Aggregate($"{condition}:", (found, booking) => $"{found} {bookings.IndexOf(booking)}")
            ),
            await conditions.ToAsyncEnumerable()
                .Select(async (condition, _, _) => await
                    memory.Entities<Booking>()
                        .Matching(condition)
                        .OrderBy(booking => bookings.IndexOf(booking))
                        .AggregateAsync($"{condition}:", (found, booking) => $"{found} {bookings.IndexOf(booking)}")
                ).ToListAsync()
        );
    }
}
