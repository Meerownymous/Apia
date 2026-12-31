using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of a seat: its SeatId.</summary>
public sealed class SeatIdentity() : IdentityEnvelope<Seat>(seat => seat.SeatId);
