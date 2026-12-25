using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>
/// The given condition if Apia's condition language has all of it, or else a condition that a function makes.
/// </summary>
// The function gets the first part that the language does not have.
public sealed class LanguageHeldCondition<T>(
    Expression<Func<T, bool>> condition,
    Func<string, Expression<Func<T, bool>>> constructAsCondition
) : ConditionEnvelope<T>(
    () =>
        Refused(condition.Body)
            .Match(constructAsCondition, _ => condition)
)
{
    /// <summary>
    /// The first part of this piece that the language does not have, or <see cref="None"/> if it has all parts.
    /// </summary>
    private static OneOf<string, None> Refused(Expression piece) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece switch
        {
            ConstantExpression constant when !HoldsStorableTexts(constant.Value) => "a text with a NUL or half of a surrogate pair",
            ConstantExpression => new None(typeof(string)),
            MemberExpression { Expression: ParameterExpression } => new None(typeof(string)),
            UnaryExpression unary when Holds(unary) => Refused(unary.Operand),
            BinaryExpression binary when Holds(binary) => Refused([binary.Left, binary.Right]),
            MethodCallExpression call when NarrowsAString(call) || TestsAContainment(call)
                => Refused(
                    Pieces(call)
                ),
            MethodCallExpression call when AsksAnItem(call) => new None(typeof(string)),
            _ => Construct(piece),
        };
#pragma warning restore STRICT1022

    /// <summary>Whether every text in the value can be stored.</summary>
    // True for a value without texts.
    private static bool HoldsStorableTexts(object? value) =>
        // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
        value switch
        {
            string text => new IsStorable(text)
                .Holds(),
            IEnumerable<string> texts => texts.All(HoldsStorableTexts),
            _ => true
        };
#pragma warning restore STRICT1022

    /// <summary>The first part of these pieces that the language does not have.</summary>
    private static OneOf<string, None> Refused(IEnumerable<Expression> pieces) =>
        pieces.Aggregate<Expression, OneOf<string, None>>(
            new None(typeof(string)),
            (found, piece) => found.Match(
                _ => found,
                _ => Refused(piece)
            )
        );

    /// <summary>The object that the method is called on, if there is one, and then the arguments.</summary>
    private static IEnumerable<Expression> Pieces(MethodCallExpression call) =>
        call.Object is { } instance ? call.Arguments.Prepend(instance) : call.Arguments;

    /// <summary>
    /// Whether the language has this operation: a negation, or a conversion that the compiler adds around a member.
    /// </summary>
    private static bool Holds(UnaryExpression unary) =>
        unary.NodeType is ExpressionType.Not
            or ExpressionType.Convert
            or ExpressionType.ConvertChecked;

    /// <summary>
    /// Whether the language has this operation: a comparison, or &amp;&amp; or || between two comparisons.
    /// </summary>
    private static bool Holds(BinaryExpression binary) =>
        binary.NodeType is ExpressionType.Equal
            or ExpressionType.NotEqual
            or ExpressionType.LessThan
            or ExpressionType.LessThanOrEqual
            or ExpressionType.GreaterThan
            or ExpressionType.GreaterThanOrEqual
            or ExpressionType.AndAlso
            or ExpressionType.OrElse;

    /// <summary>
    /// Whether this call is Contains, StartsWith or EndsWith of a string, called with string values only.
    /// </summary>
    private static bool NarrowsAString(MethodCallExpression call) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        call.Method.DeclaringType == typeof(string)
            && call.Method.Name is "Contains" or "StartsWith" or "EndsWith"
            && call.Method.GetParameters()
                .All(parameter => parameter.ParameterType == typeof(string))
            && call.Arguments.All(argument => argument is ConstantExpression);
#pragma warning restore STRICT1022

    /// <summary>
    /// Whether this call is Any over a member array, such as <c>post.Tags.Any(tag => ids.Contains(tag.Id))</c>.
    /// </summary>
    private static bool AsksAnItem(MethodCallExpression call) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        call.Method.DeclaringType == typeof(Enumerable)
            && call.Method.Name == "Any"
            && call.Arguments is
            [
                MemberExpression { Expression: ParameterExpression, Type.IsArray: true },
                LambdaExpression { Body: MethodCallExpression test } item
            ]
            && TestsAContainment(test)
            && NamesAKey(test.Arguments[^1], item.Parameters[0]);
#pragma warning restore STRICT1022

    /// <summary>Whether the piece is a Guid or string member of the item.</summary>
    private static bool NamesAKey(Expression piece, ParameterExpression item) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece is MemberExpression member
            && member.Expression == item
            && (member.Type == typeof(Guid) || member.Type == typeof(string));
#pragma warning restore STRICT1022

    /// <summary>
    /// Whether this call asks if a collection of values contains a member, in one of the two forms that C# gives it.
    /// </summary>
    private static bool TestsAContainment(MethodCallExpression call) =>
        call.Method.Name == "Contains" && (Enumerates(call) || Collects(call));

    private static bool Enumerates(MethodCallExpression call) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        call.Method.DeclaringType == typeof(Enumerable)
            && call.Arguments is [ConstantExpression, _];
#pragma warning restore STRICT1022

    private static bool Collects(MethodCallExpression call) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        call.Object is ConstantExpression
            && call.Method.DeclaringType is { } holder
            && holder.GetInterfaces()
                .Any(IsCollection);
#pragma warning restore STRICT1022

    private static bool IsCollection(Type shape) =>
        shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(ICollection<>);

    /// <summary>The name of this construct, with the C# code of the piece.</summary>
    private static string Construct(Expression piece) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece switch
        {
            MethodCallExpression { Method.DeclaringType: { } holder } call
                => $"{holder.Name}.{call.Method.Name} in {call}",
            MethodCallExpression call => $"{call.Method.Name} in {call}",
            _ => $"{piece.NodeType} in {piece}",
        };
#pragma warning restore STRICT1022
}
