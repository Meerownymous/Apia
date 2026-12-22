using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a reel, given by its medium id.</summary>
public sealed class ReelIdentity() : IdentityEnvelope<Reel>(entity => entity.MediumId);
