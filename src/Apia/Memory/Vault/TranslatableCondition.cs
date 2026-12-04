using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>
/// A condition stated in Apia's condition language: the subset of condition expressions every backend
/// translates, written down on <see cref="IVault{T}.Matching"/>. A construct outside the language stops
/// the read with a message naming that construct, so a condition one backend would translate and
/// another would evaluate in process reaches neither — see
/// docs/adr/0005-every-backend-behaves-the-same.md.
/// <para>
/// It is asked of a condition whose values already stand as the values they evaluate to, so a piece
/// that stands as a value is a value and every other piece is one the backend beneath has to translate
/// — see <see cref="ValuedCondition{T}"/> and
/// docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md.
/// </para>
/// </summary>
public sealed class TranslatableCondition<T>(Expression<Func<T, bool>> condition) : ICondition<T>
{
    public Expression<Func<T, bool>> Statement()
        => Refused(condition.Body).Match<Expression<Func<T, bool>>>(
            construct => throw new InvalidOperationException(
                $"A condition on {typeof(T).Name} uses {construct}, which Apia's condition language " +
                "does not hold. The language is written down on IVault<T>.Matching: it holds a member " +
                "of the entity read, a value, comparisons of those joined by &&, || and !, the " +
                "narrowing reads of a string, and a containment test over a collection of values. " +
                "Narrow by what the language holds and work the rest out over what the read returns, " +
                "or give the query an override."),
            _ => condition);

    /// <summary>
    /// The first construct this piece holds that the language does not, and <see cref="None"/> where the
    /// language holds every one of them.
    /// </summary>
    private static OneOf<string, None> Refused(Expression piece)
        => piece switch
        {
            ConstantExpression => new None(),
            MemberExpression { Expression: ParameterExpression } => new None(),
            UnaryExpression unary when Holds(unary) => Refused(unary.Operand),
            BinaryExpression binary when Holds(binary) => Refused([binary.Left, binary.Right]),
            MethodCallExpression call when NarrowsAString(call) || TestsAContainment(call)
                => Refused(Pieces(call)),
            _ => Construct(piece),
        };

    /// <summary>The first construct these pieces hold that the language does not.</summary>
    private static OneOf<string, None> Refused(IEnumerable<Expression> pieces)
        => pieces.Aggregate<Expression, OneOf<string, None>>(
            new None(),
            (found, piece) => found.Match<OneOf<string, None>>(
                construct => construct,
                _ => Refused(piece)));

    /// <summary>What a call is made on, where it is made on something, and the arguments it is made with.</summary>
    private static IEnumerable<Expression> Pieces(MethodCallExpression call)
        => call.Object is { } instance ? call.Arguments.Prepend(instance) : call.Arguments;

    /// <summary>
    /// Whether the language holds this one-piece construct: a negation, and the conversion a compiler
    /// writes around a member to compare it.
    /// </summary>
    private static bool Holds(UnaryExpression unary)
        => unary.NodeType is ExpressionType.Not
            or ExpressionType.Convert
            or ExpressionType.ConvertChecked;

    /// <summary>
    /// Whether the language holds this two-piece construct: a comparison of two pieces, and the joining
    /// of two comparisons.
    /// </summary>
    private static bool Holds(BinaryExpression binary)
        => binary.NodeType is ExpressionType.Equal
            or ExpressionType.NotEqual
            or ExpressionType.LessThan
            or ExpressionType.LessThanOrEqual
            or ExpressionType.GreaterThan
            or ExpressionType.GreaterThanOrEqual
            or ExpressionType.AndAlso
            or ExpressionType.OrElse;

    /// <summary>
    /// Whether this call is one of the three narrowing reads of a string, asked with values. An
    /// overload taking anything besides strings stays outside the language, because what a backend
    /// makes of a comparison rule is its own.
    /// </summary>
    private static bool NarrowsAString(MethodCallExpression call)
        => call.Method.DeclaringType == typeof(string)
            && call.Method.Name is "Contains" or "StartsWith" or "EndsWith"
            && call.Method.GetParameters().All(parameter => parameter.ParameterType == typeof(string))
            && call.Arguments.All(argument => argument is ConstantExpression);

    /// <summary>
    /// Whether this call asks a collection of values whether one of them is a member's value, in either
    /// of the two shapes C# writes it in.
    /// </summary>
    private static bool TestsAContainment(MethodCallExpression call)
        => call.Method.Name == "Contains" && (Enumerates(call) || Collects(call));

    private static bool Enumerates(MethodCallExpression call)
        => call.Method.DeclaringType == typeof(Enumerable)
            && call.Arguments is [ConstantExpression, _];

    private static bool Collects(MethodCallExpression call)
        => call.Object is ConstantExpression
            && call.Method.DeclaringType is { } holder
            && holder.GetInterfaces().Any(Collected);

    private static bool Collected(Type carried)
        => carried.IsGenericType && carried.GetGenericTypeDefinition() == typeof(ICollection<>);

    /// <summary>The construct this piece is, named beside the C# the author wrote it as.</summary>
    private static string Construct(Expression piece)
        => piece switch
        {
            MethodCallExpression { Method.DeclaringType: { } holder } call
                => $"{holder.Name}.{call.Method.Name} in {call}",
            MethodCallExpression call => $"{call.Method.Name} in {call}",
            _ => $"{piece.NodeType} in {piece}",
        };
}
