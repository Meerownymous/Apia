using System.Reflection;
using System.Runtime.CompilerServices;

namespace Apia.Memory.Branch.Questions;

/// <summary>Whether a class has its own Equals.</summary>
// An inherited Equals does not count, for it knows nothing of what the class adds.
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
    /// <summary>Equals methods the class declares.</summary>
    private static IEnumerable<MethodInfo> Equalities(Type holder) =>
        holder
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(method => method.Name == nameof(Equals))
            .Where(method => ComparesTo(typeof(object), method) || ComparesTo(holder, method));

    /// <summary>Whether the method compares to an object of this class only.</summary>
    private static bool ComparesTo(Type other, MethodInfo method) =>
        method.GetParameters() is [var parameter] && parameter.ParameterType == other;

    /// <summary>Whether the method is written in the source.</summary>
    // The compiler marks the ones it adds to a record.
    private static bool IsWrittenOut(MethodInfo method) =>
        !method.IsDefined(typeof(CompilerGeneratedAttribute));
}
