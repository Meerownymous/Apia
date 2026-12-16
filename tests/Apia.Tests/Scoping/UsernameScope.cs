using System.Linq.Expressions;
using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>The user of one name, who alone sees, changes and removes their own entry.</summary>
public sealed class UsernameScope(string username)
    : ScopeEnvelope<User>(
        user => user.Username == username,
        () => (Expression<Func<User, bool>>)(user => user.Username == username)
    );
