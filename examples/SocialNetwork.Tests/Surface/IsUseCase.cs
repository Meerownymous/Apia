using Apia;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Surface;

/// <summary>The fact that an interface is a use case, with any wish and outcome.</summary>
public sealed class IsUseCase(Type declaredInterface)
    : FactEnvelope(() =>
        declaredInterface.IsGenericType && declaredInterface.GetGenericTypeDefinition() == typeof(IUseCase<,>)
    );
