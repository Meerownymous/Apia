using System.Reflection;

namespace Apia.Memory.Branch.Questions;

/// <summary>Whether a class has a field whose value isn't shown by any of the given members.</summary>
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
        for (var ancestor = given; ancestor.BaseType is { } parent; ancestor = parent)
            yield return ancestor;
    }

    private static IEnumerable<(Type Holder, string Name)> DeclaredFields(Type given) =>
        given
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(field => (given, field.Name));

    private static IEnumerable<(Type Holder, string Name)> ShownFields(MemberInfo member) =>
        member.DeclaringType is { } holder
            ? [
                (holder, member.Name),
                (holder, $"<{member.Name}>k__BackingField")
            ]
            : [];
}
