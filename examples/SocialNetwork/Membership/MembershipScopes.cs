using Apia.Memory.Scope;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.UseCases;

namespace SocialNetwork.Membership;

/// <summary>Scopes that allow changes only to members.</summary>
// Every other entity can only be read.
public sealed class MembershipScopes() : ScopesEnvelope(
    new ContextScopes(typeof(Member))
);
