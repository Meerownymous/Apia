using System.Reflection;
using System.Runtime.CompilerServices;

namespace Apia.Memory.Branch.Questions;

/// <summary>The fact that a class itself defines when two of its objects are equal; one it inherits leaves it false.</summary>
// An inherited equality knows nothing of what the class adds.
public sealed class DefinesEquality(Type holder)
    : FactEnvelope(() =>
        new IsWrittenByHand(holder)
            .Holds()
            && Equalities(holder)
                .Any(method => ComparesTo(typeof(object), method))
            && Equalities(holder)
                .Any(IsWrittenOut)
    )
{
    /// <summary>The methods by which the class compares its objects to another one.</summary>
    private static IEnumerable<MethodInfo> Equalities(Type holder) =>
        holder
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(method => method.Name == nameof(Equals))
            .Where(method => ComparesTo(typeof(object), method) || ComparesTo(holder, method));

    /// <summary>Whether the method takes one such object to compare to.</summary>
    private static bool ComparesTo(Type other, MethodInfo method) =>
        method.GetParameters() is [var parameter] && parameter.ParameterType == other;

    /// <summary>Whether the source holds the method; the compiler marks those it adds to a record.</summary>
    private static bool IsWrittenOut(MethodInfo method) =>
        !method.IsDefined(typeof(CompilerGeneratedAttribute));
}
