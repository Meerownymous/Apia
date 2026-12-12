using Apia.Memory.Scope;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.SocialGraph;

/// <summary>Follows unrestricted, every other entity read only.</summary>
public sealed class SocialGraphScopes() : ScopesEnvelope(
    new ContextScopes(typeof(Follow))
);
