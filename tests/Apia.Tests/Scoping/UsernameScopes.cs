using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes of the user of one name, who alone sees, changes and removes their own entry.</summary>
public sealed class UsernameScopes(string username) : ScopesEnvelope(
    new EntityScopes<User>(user => user.Username == username)
);
