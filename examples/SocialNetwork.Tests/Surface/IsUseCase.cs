using Apia;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Surface;

/// <summary>Whether the declared interface is a use case, for any wish and outcome.</summary>
public sealed class IsUseCase(Type declaredInterface)
    : FactEnvelope(() =>
        declaredInterface.IsGenericType && declaredInterface.GetGenericTypeDefinition() == typeof(IUseCase<,>)
    );
