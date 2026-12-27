using System.Reflection;

namespace Apia.Memory.Branch.Questions;

/// <summary>Whether a class has a field whose value no given member shows.</summary>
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
    /// <summary>The class and all its base classes, except object.</summary>
    private static IEnumerable<Type> Ancestry(Type given)
    {
        // System.Type answers null for the base of object.
        for (var ancestor = given; ancestor.BaseType is { } parent; ancestor = parent)
            yield return ancestor;
    }

    /// <summary>Fields the class itself declares, by class and name.</summary>
    private static IEnumerable<(Type Holder, string Name)> Fields(Type given) =>
        given
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Select(field => (given, field.Name));

    /// <summary>Fields the member may show.</summary>
    // A property shows the field that the compiler makes for it.
    private static IEnumerable<(Type Holder, string Name)> ShownFields(MemberInfo member) =>
        member.DeclaringType is { } holder
            ? [
                (holder, member.Name),
                (holder, $"<{member.Name}>k__BackingField")
            ]
            : [];
}
