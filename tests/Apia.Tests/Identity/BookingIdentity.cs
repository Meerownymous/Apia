using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of a booking: its BookingId.</summary>
public sealed class BookingIdentity() : IdentityEnvelope<Booking>(entity => entity.BookingId);
