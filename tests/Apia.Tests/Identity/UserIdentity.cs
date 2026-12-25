using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>The identity of a user, which is its UserId.</summary>
public sealed class UserIdentity() : IdentityEnvelope<User>(entity => entity.UserId);
