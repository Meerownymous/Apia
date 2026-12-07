using Apia.Identity;
using Apia.Tests.Entities;

namespace Apia.Tests.Identity;

public sealed class UserId() : IdentityEnvelope<User>(entity => entity.UserId);
