using System.Linq.Expressions;
using Apia.Scope;
using Apia.Tests.Entities;
using OneOf;

namespace Apia.Tests.Scoping;

/// <summary>A user under their name, who alone sees, changes and removes their own entry.</summary>
public sealed class UsernameScope(string username) : IScope<User>
{
    public bool Includes(User entity) => entity.Username == username;

    public bool CanWrite(User entity) => entity.Username == username;

    public bool CanDelete(User entity) => entity.Username == username;

    public OneOf<Expression<Func<User, bool>>, None> Condition() =>
        (Expression<Func<User, bool>>)(user => user.Username == username);
}
