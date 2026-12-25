using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of a concert: its ConcertId.</summary>
public sealed class ConcertIdentity() : IdentityEnvelope<Concert>(entity => entity.ConcertId);
