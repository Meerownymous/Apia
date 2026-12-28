using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>Condition within Apia's condition language, or else one that a function makes.</summary>
// The function gets the first part the language lacks.
public sealed class LanguageHeldCondition<T>(
    Expression<Func<T, bool>> condition,
    Func<string, Expression<Func<T, bool>>> constructAsCondition
) : ConditionEnvelope<T>(
    () =>
        FirstUnsupportedPart(condition.Body)
            .Match(constructAsCondition, _ => condition)
)
{
    private static OneOf<string, None> FirstUnsupportedPart(Expression piece) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece switch
        {
            ConstantExpression constant when !HoldsStorableTexts(constant) => "a text with a NUL or half of a surrogate pair",
            ConstantExpression => new None(typeof(string)),
            MemberExpression { Expression: ParameterExpression } => new None(typeof(string)),
            UnaryExpression unary when SupportsOperation(unary) => FirstUnsupportedPart(unary.Operand),
            BinaryExpression binary when SupportsOperation(binary) => FirstUnsupportedPart([binary.Left, binary.Right]),
            MethodCallExpression call when IsConstantStringSearch(call) || IsContainsCall(call)
                => FirstUnsupportedPart(
                    InstanceAndArguments(call)
                ),
            MethodCallExpression call when IsAnyOverItems(call) => new None(typeof(string)),
            _ => NamedConstruct(piece),
        };
#pragma warning restore STRICT1022

    private static bool HoldsStorableTexts(ConstantExpression constant) =>
        // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
        constant.Value switch
        {
            string text => new IsStorable(text)
                .Holds(),
            IEnumerable<string> texts => texts.OfType<string>()
                .All(text =>
                    new IsStorable(text)
                        .Holds()
                ),
            _ => true
        };
#pragma warning restore STRICT1022

    private static OneOf<string, None> FirstUnsupportedPart(IEnumerable<Expression> pieces) =>
        pieces.Aggregate<Expression, OneOf<string, None>>(
            new None(typeof(string)),
            (found, piece) => found.Match(
                _ => found,
                _ => FirstUnsupportedPart(piece)
            )
        );

    private static IEnumerable<Expression> InstanceAndArguments(MethodCallExpression call) =>
        call.Object is { } instance ? call.Arguments.Prepend(instance) : call.Arguments;

    private static bool SupportsOperation(UnaryExpression unary) =>
        unary.NodeType is ExpressionType.Not
            or ExpressionType.Convert
            or ExpressionType.ConvertChecked;

    private static bool SupportsOperation(BinaryExpression binary) =>
        binary.NodeType is ExpressionType.Equal
            or ExpressionType.NotEqual
            or ExpressionType.LessThan
            or ExpressionType.LessThanOrEqual
            or ExpressionType.GreaterThan
            or ExpressionType.GreaterThanOrEqual
            or ExpressionType.AndAlso
            or ExpressionType.OrElse;

    private static bool IsConstantStringSearch(MethodCallExpression call) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        call.Method.DeclaringType == typeof(string)
            && call.Method.Name is "Contains" or "StartsWith" or "EndsWith"
            && call.Method.GetParameters()
                .All(parameter => parameter.ParameterType == typeof(string))
            && call.Arguments.All(argument => argument is ConstantExpression);
#pragma warning restore STRICT1022

    private static bool IsAnyOverItems(MethodCallExpression call) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        // Such as post.Tags.Any(tag => ids.Contains(tag.Id)).
        call.Method.DeclaringType == typeof(Enumerable)
            && call.Method.Name == "Any"
            && call.Arguments is
            [
                MemberExpression { Expression: ParameterExpression, Type.IsArray: true },
                LambdaExpression { Body: MethodCallExpression test } item
            ]
            && IsContainsCall(test)
            && IsGuidOrString(test.Arguments[^1], item.Parameters[0]);
#pragma warning restore STRICT1022

    private static bool IsGuidOrString(Expression piece, ParameterExpression item) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece is MemberExpression member
            && member.Expression == item
            && (member.Type == typeof(Guid) || member.Type == typeof(string));
#pragma warning restore STRICT1022

    private static bool IsContainsCall(MethodCallExpression call) =>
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

    private static string NamedConstruct(Expression piece) =>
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
