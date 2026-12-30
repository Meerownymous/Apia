using Apia.Memory.Scope;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.SocialGraph;

/// <summary>Scopes that only allow changes to follows.</summary>
// Every other entity can only be read.
public sealed class SocialGraphScopes() : ScopesEnvelope(new ContextScopes(typeof(Follow)));
