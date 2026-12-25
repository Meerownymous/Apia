using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a booking, which is its BookingId.</summary>
public sealed class BookingIdentity() : IdentityEnvelope<Booking>(entity => entity.BookingId);
