using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

/// <summary>Identity of a user: its UserId.</summary>
public sealed class UserIdentity() : IdentityEnvelope<User>(entity => entity.UserId);
