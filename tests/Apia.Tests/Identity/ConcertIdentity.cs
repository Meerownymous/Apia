using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class ConcertIdentity() : IdentityEnvelope<Concert>(entity => entity.ConcertId);
