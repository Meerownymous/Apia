using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>
/// The given entities, read only by conditions in Apia's condition language; a condition outside it throws, naming
/// the construct.
/// </summary>
public sealed class ConditionVerifyingEntities<T>(IEntities<T> inner) : IEntities<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        inner.Matching(
            conditions.Select(condition =>
                new LanguageVerifyingCondition(condition)
                    .Statement()
            ).ToArray()
        );

    /// <summary>
    /// A condition held to Apia's condition language (see <see cref="IEntities{T}.Matching"/>); a construct outside it
    /// stops the read with a message naming the construct.
    /// </summary>
    private sealed class LanguageVerifyingCondition(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
        () =>
            Refused(condition.Body)
                .Match<Expression<Func<T, bool>>>(
                    construct => throw new InvalidOperationException(
                        $"A condition on {typeof(T).Name} uses {construct}, which Apia's condition language " +
                        "does not hold. The language holds a member " +
                        "of the entity read, a value, comparisons of those joined by &&, || and !, the " +
                        "narrowing reads of a string, a containment test over a collection of values, and Any " +
                        "over a member array asking such a test of an item's Guid or string. " +
                        "Narrow by what the language holds and work the rest out over what the read returns, " +
                        "or give the query a warp."
                    ),
                    _ => condition
                )
    )
    {
        /// <summary>
        /// The first construct this piece holds outside the language, or <see cref="None"/> where the language holds
        /// them all.
        /// </summary>
        private static OneOf<string, None> Refused(Expression piece) =>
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

        /// <summary>Whether every text of the value is storable, as it is where the value holds none.</summary>
        private static bool HoldsStorableTexts(object? value) =>
            value switch
            {
                string text => new IsStorable(text)
                    .Holds(),
                IEnumerable<string> texts => texts.All(HoldsStorableTexts),
                _ => true
            };

        /// <summary>The first construct these pieces hold outside the language.</summary>
        private static OneOf<string, None> Refused(IEnumerable<Expression> pieces) =>
            pieces.Aggregate<Expression, OneOf<string, None>>(
                new None(typeof(string)),
                (found, piece) => found.Match(
                    _ => found,
                    _ => Refused(piece)
                )
            );

        /// <summary>What a call is made on, where it has an instance, followed by its arguments.</summary>
        private static IEnumerable<Expression> Pieces(MethodCallExpression call) =>
            call.Object is { } instance ? call.Arguments.Prepend(instance) : call.Arguments;

        /// <summary>
        /// Whether the language holds this one-piece construct: a negation, or the conversion a compiler writes around
        /// a member.
        /// </summary>
        private static bool Holds(UnaryExpression unary) =>
            unary.NodeType is ExpressionType.Not
                or ExpressionType.Convert
                or ExpressionType.ConvertChecked;

        /// <summary>
        /// Whether the language holds this two-piece construct: a comparison, or a join of comparisons.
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
        /// Whether this call is a string's Contains, StartsWith or EndsWith, taking strings only and asked with values.
        /// </summary>
        private static bool NarrowsAString(MethodCallExpression call) =>
            call.Method.DeclaringType == typeof(string)
                && call.Method.Name is "Contains" or "StartsWith" or "EndsWith"
                && call.Method.GetParameters()
                    .All(parameter => parameter.ParameterType == typeof(string))
                && call.Arguments.All(argument => argument is ConstantExpression);

        /// <summary>
        /// Whether this call is Any over a member array, asking whether a collection of values holds a Guid or string
        /// of the item.
        /// </summary>
        private static bool AsksAnItem(MethodCallExpression call) =>
            call.Method.DeclaringType == typeof(Enumerable)
                && call.Method.Name == "Any"
                && call.Arguments is
                [
                    MemberExpression { Expression: ParameterExpression, Type.IsArray: true },
                    LambdaExpression { Body: MethodCallExpression test } item
                ]
                && TestsAContainment(test)
                && NamesAKey(test.Arguments[^1], item.Parameters[0]);

        /// <summary>Whether the piece is a Guid or string member of the item.</summary>
        private static bool NamesAKey(Expression piece, ParameterExpression item) =>
            piece is MemberExpression member
                && member.Expression == item
                && (member.Type == typeof(Guid) || member.Type == typeof(string));

        /// <summary>
        /// Whether this call asks a collection of values whether it holds a member's value, in either shape C# writes
        /// it in.
        /// </summary>
        private static bool TestsAContainment(MethodCallExpression call) =>
            call.Method.Name == "Contains" && (Enumerates(call) || Collects(call));

        private static bool Enumerates(MethodCallExpression call) =>
            call.Method.DeclaringType == typeof(Enumerable)
                && call.Arguments is [ConstantExpression, _];

        private static bool Collects(MethodCallExpression call) =>
            call.Object is ConstantExpression
                && call.Method.DeclaringType is { } holder
                && holder.GetInterfaces()
                    .Any(IsCollection);

        private static bool IsCollection(Type shape) =>
            shape.IsGenericType && shape.GetGenericTypeDefinition() == typeof(ICollection<>);

        /// <summary>The construct this piece is, named beside the C# the author wrote it as.</summary>
        private static string Construct(Expression piece) =>
            piece switch
            {
                MethodCallExpression { Method.DeclaringType: { } holder } call
                    => $"{holder.Name}.{call.Method.Name} in {call}",
                MethodCallExpression call => $"{call.Method.Name} in {call}",
                _ => $"{piece.NodeType} in {piece}",
            };
    }
}
