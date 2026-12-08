using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class UserIdentity() : IdentityEnvelope<User>(entity => entity.UserId);
