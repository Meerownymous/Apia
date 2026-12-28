using System.Reflection;
using System.Runtime.CompilerServices;

namespace Apia.Memory.Branch.Questions;

/// <summary>Whether a class has its own Equals.</summary>
// An inherited Equals does not count, for it knows nothing of what the class adds.
public sealed class DefinesEquality(Type holder)
    : FactEnvelope(() =>
        new IsWrittenByHand(holder)
            .Holds()
            && DeclaredEqualsMethods(holder)
                .Any(method => TakesOnly(typeof(object), method))
            && DeclaredEqualsMethods(holder)
                .Any(IsWrittenInSource)
    )
{
    private static IEnumerable<MethodInfo> DeclaredEqualsMethods(Type holder) =>
        holder
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(method => method.Name == nameof(Equals))
            .Where(method => TakesOnly(typeof(object), method) || TakesOnly(holder, method));

    private static bool TakesOnly(Type other, MethodInfo method) =>
        method.GetParameters() is [var parameter] && parameter.ParameterType == other;

    private static bool IsWrittenInSource(MethodInfo method) =>
        // The compiler marks the ones it adds to a record.
        !method.IsDefined(typeof(CompilerGeneratedAttribute));
}
