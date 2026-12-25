using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a rental, which is its RentalId.</summary>
public sealed class RentalIdentity() : IdentityEnvelope<Rental>(entity => entity.RentalId);
