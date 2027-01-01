using Apia.Memory.Entities;
using Apia.Tests.Entities;

namespace Apia.Tests.Storing;

/// <summary>Whether a booking belongs to the guest, or has no guest if none is given.</summary>
public sealed class IsOfGuest(params Guid[] guests) : ConditionEnvelope<Booking>(
    new ValueResolvingCondition<Booking>(booking =>
        booking.GuestId == guests.Cast<Guid?>()
            .DefaultIfEmpty()
            .First()
    )
);
