using System.Runtime.CompilerServices;

namespace Apia.Memory.Branch.Questions;

/// <summary>The fact that neither the SDK, nor the compiler, nor the library of the unions brings a class.</summary>
public sealed class IsWrittenByHand(Type given)
    : FactEnvelope(() =>
        !given.IsDefined(typeof(CompilerGeneratedAttribute), false)
            && $"{given.Assembly.GetName().Name}" is not (UNIONS or LARGE_UNIONS)
            && !new IsFromSdk(given)
                .Holds()
    )
{
    private const string UNIONS = "OneOf";
    private const string LARGE_UNIONS = "OneOf.Extended";
}
