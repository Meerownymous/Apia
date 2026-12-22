using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a rental, given by its rental id.</summary>
public sealed class RentalIdentity() : IdentityEnvelope<Rental>(entity => entity.RentalId);
