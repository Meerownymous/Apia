using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Scoping;

/// <summary>A scope that includes no post.</summary>
public sealed class ForbiddingPostScope()
    : ScopeEnvelope<Post>(
        _ => false,
        () => new NoneIncluded(typeof(Post))
    );
