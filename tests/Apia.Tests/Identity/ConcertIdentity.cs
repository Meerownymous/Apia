using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a concert, which is its ConcertId.</summary>
public sealed class ConcertIdentity() : IdentityEnvelope<Concert>(entity => entity.ConcertId);
