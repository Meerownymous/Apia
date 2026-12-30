using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>Scopes in which a user sees, changes and removes only their own entry.</summary>
// The user is identified by their username.
public sealed class UsernameScopes(string username) : ScopesEnvelope(new EntityScopes<User>(user => user.Username == username));
