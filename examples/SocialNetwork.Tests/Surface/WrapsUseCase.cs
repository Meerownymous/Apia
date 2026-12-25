using Apia;
using Apia.Memory;

namespace SocialNetwork.Tests.Surface;

/// <summary>The fact that a use case wraps another one, which a function makes from a memory.</summary>
public sealed class WrapsUseCase(Type useCase)
    : FactEnvelope(() =>
        useCase.GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .Any(parameter =>
                parameter.IsGenericType
                && parameter.GetGenericTypeDefinition() == typeof(Func<,>)
                && parameter.GetGenericArguments()[0] == typeof(IMemory)
                && new IsUseCase(parameter.GetGenericArguments()[1])
                    .Holds()
            )
    );
