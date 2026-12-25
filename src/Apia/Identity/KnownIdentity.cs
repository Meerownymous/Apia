namespace Apia.Identity;

/// <summary>The identity of an entity among the given identities, which throws InvalidOperationException where none is known.</summary>
public sealed class KnownIdentity<T>(IIdentities identities)
    : IdentityEnvelope<T>(() =>
        identities.Identity<T>()
            .Match(
                id => id,
                _ => throw new InvalidOperationException(
                    $"No identity was given for {typeof(T).Name}. Compose the memory with an "
                    + $"EntityBlueprint<{typeof(T).Name}>."
                )
            )
    );
