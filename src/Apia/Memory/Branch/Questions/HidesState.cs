using System.Reflection;

namespace Apia.Memory.Branch.Questions;

/// <summary>Whether a class has a field whose value no given member shows.</summary>
public sealed class HidesState(Type holder, IEnumerable<MemberInfo> shownMembers)
    : FactEnvelope(() =>
        ClassAndBases(holder)
            .Where(ancestor =>
                new IsWrittenByHand(ancestor)
                    .Holds()
            ).SelectMany(DeclaredFields)
            .Except(
                shownMembers.SelectMany(ShownFields)
            ).Any()
    )
{
    private static IEnumerable<Type> ClassAndBases(Type given)
    {
        // System.Type answers null for the base of object.
        for (var ancestor = given; ancestor.BaseType is { } parent; ancestor = parent)
            yield return ancestor;
    }

    private static IEnumerable<(Type Holder, string Name)> DeclaredFields(Type given) =>
        given
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(field => (given, field.Name));

    private static IEnumerable<(Type Holder, string Name)> ShownFields(MemberInfo member) =>
        // A property shows the field that the compiler makes for it.
        member.DeclaringType is { } holder
            ? [
                (holder, member.Name),
                (holder, $"<{member.Name}>k__BackingField")
            ]
            : [];
}
