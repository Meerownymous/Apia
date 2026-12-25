using Apia.Identity;

namespace Apia.Tests.Identity;

/// <summary>The identities of the example entities.</summary>
// Note is missing on purpose.
public sealed class ExampleIdentities() : IdentitiesEnvelope(() =>
    new ExampleBlueprint()
        .Identities()
);
