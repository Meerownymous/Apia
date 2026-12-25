using Apia.Memory.Store;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Surface;

/// <summary>Every use case of the social network.</summary>
public sealed class AllUseCases()
    : ReadOnlyCollectionEnvelope<Type>(() =>
        typeof(IUseCase<,>)
            .Assembly
            .GetTypes()
            .Where(declared =>
                declared.GetInterfaces()
                    .Any(implemented =>
                        new IsUseCase(implemented)
                            .Holds()
                    )
            ).ToList()
    );
