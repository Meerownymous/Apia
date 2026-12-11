using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a concert, given by its concert id.</summary>
public sealed class ConcertIdentity() : IdentityEnvelope<Concert>(entity => entity.ConcertId);
