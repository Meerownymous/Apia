namespace Apia.Memory.Branch.Questions;

/// <summary>The fact that a class is part of the .NET SDK.</summary>
public sealed class IsFromSdk(Type given)
    : FactEnvelope(() =>
        $"{given.Assembly.GetName().Name}".StartsWith(SDK_PREFIX, StringComparison.Ordinal)
    )
{
    private const string SDK_PREFIX = "System.";
}
