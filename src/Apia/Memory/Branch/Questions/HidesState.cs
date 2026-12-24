using System.Reflection;

namespace Apia.Memory.Branch.Questions;

/// <summary>The fact that a class holds a field whose value none of the given members shows.</summary>
public sealed class HidesState(Type holder, IEnumerable<MemberInfo> shownMembers)
    : FactEnvelope(() =>
        Ancestry(holder)
            .Where(ancestor =>
                new IsWrittenByHand(ancestor)
                    .Holds()
            ).SelectMany(Fields)
            .Except(
                shownMembers.SelectMany(ShownFields)
            ).Any()
    )
{
    /// <summary>The class and those it derives from.</summary>
    private static IEnumerable<Type> Ancestry(Type given)
    {
        // System.Type answers null for the base of object.
        for (var ancestor = given; ancestor.BaseType is { } parent; ancestor = parent)
            yield return ancestor;
    }

    /// <summary>The fields the class itself declares, by class and name.</summary>
    private static IEnumerable<(Type? Holder, string Name)> Fields(Type given) =>
        given
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(field => (field.DeclaringType, field.Name));

    /// <summary>The fields the member may show: itself, or the one the compiler keeps a property in.</summary>
    private static IEnumerable<(Type? Holder, string Name)> ShownFields(MemberInfo member) =>
    [
        (member.DeclaringType, member.Name),
        (member.DeclaringType, $"<{member.Name}>k__BackingField")
    ];
}
