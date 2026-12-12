using Apia.Memory.Scope;
using SocialNetwork.Membership.UseCases.Members;
using SocialNetwork.UseCases;

namespace SocialNetwork.Membership;

/// <summary>Members unrestricted, every other entity read only.</summary>
public sealed class MembershipScopes() : ScopesEnvelope(
    new ContextScopes(typeof(Member))
);
