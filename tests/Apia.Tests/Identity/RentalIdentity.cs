using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of a rental: its RentalId.</summary>
public sealed class RentalIdentity() : IdentityEnvelope<Rental>(entity => entity.RentalId);
