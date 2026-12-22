using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a booking, given by its booking id.</summary>
public sealed class BookingIdentity() : IdentityEnvelope<Booking>(entity => entity.BookingId);
