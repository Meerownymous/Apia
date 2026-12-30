namespace Apia.Identity;

/// <summary>Identity of an entity, which throws InvalidOperationException on first use if it is unknown.</summary>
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
