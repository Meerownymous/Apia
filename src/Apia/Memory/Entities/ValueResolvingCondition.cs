using System.Linq.Expressions;
using Apia.Null;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>
/// Condition that keeps one <c>DateTime.UtcNow</c> for the whole read.
/// </summary>
public sealed class ValueResolvingCondition<T>(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
    () =>
        Stated(
            condition,
            Restated(condition.Body).Expression
        )
)
{
    /// <summary>Condition with this body, or the original if the body is unchanged.</summary>
    private static Expression<Func<T, bool>> Stated(Expression<Func<T, bool>> condition, Expression body) =>
        body == condition.Body
            ? condition
            : Expression.Lambda<Func<T, bool>>(body, condition.Parameters);

    /// <summary>Node as a piece, replaced by its value if it does not use the entity.</summary>
    // A node of unknown shape stays and counts as one that uses the entity.
    private static Piece Restated(Expression node) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        node switch
        {
            ParameterExpression => new Piece(node, true),
            ConstantExpression => new Piece(node, false),
            UnaryExpression unary => Valued(
                Rebuilt(unary)
            ),
            BinaryExpression binary => Valued(
                Rebuilt(binary)
            ),
            MemberExpression member => Valued(
                Rebuilt(member)
            ),
            MethodCallExpression call when SearchesASpan(call) => Restated(
                Enumerated(call)
            ),
            MethodCallExpression call => Valued(
                Rebuilt(call)
            ),
            ConditionalExpression choice => Valued(
                Rebuilt(choice)
            ),
            InvocationExpression invocation => Valued(
                Rebuilt(invocation)
            ),
            NewExpression construction => Valued(
                Rebuilt(construction)
            ),
            NewArrayExpression array => Valued(
                Rebuilt(array)
            ),
            TypeBinaryExpression test => Valued(
                Rebuilt(test)
            ),
            LambdaExpression lambda => Rebuilt(lambda),
            _ => new Piece(node, true),
        };
#pragma warning restore STRICT1022

    /// <summary>Piece, replaced by its value if it does not use the entity.</summary>
    // A span stays, for a constant cannot hold one.
    private static Piece Valued(Piece piece) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece.NamesEntity || piece.Expression is ConstantExpression || piece.Expression.Type.IsByRefLike
            ? piece
            : Value(piece);
#pragma warning restore STRICT1022

    /// <summary>Whether this is the span search that C# 14 writes for the Contains of an array.</summary>
    private static bool SearchesASpan(MethodCallExpression call) =>
        call.Method.DeclaringType == typeof(MemoryExtensions)
            && call.Method.Name == "Contains"
            && call.Arguments.Count == 2
            && SpannedArray(call.Arguments[0])
                .Match(_ => true, _ => false);

    /// <summary>Same search in the array itself, as C# 13 wrote it.</summary>
    private static Expression Enumerated(MethodCallExpression call) =>
        SpannedArray(call.Arguments[0])
            .Match<Expression>(
                array =>
                    Expression.Call(
                        typeof(Enumerable),
                        nameof(Enumerable.Contains),
                        [
                            // .NET gives null for a type that is no array, and SpannedArray gives only arrays.
                            new NoNull<Type>(
                                array.Type.GetElementType(),
                                () => new InvalidOperationException($"{array.Type} is no array.")
                            ).Value()
                        ],
                        array,
                        call.Arguments[1]
                    ),
                _ => call
            );

    /// <summary>Array converted to a span here, or <see cref="None"/>.</summary>
    private static OneOf<Expression, None> SpannedArray(Expression piece) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece switch
        {
            MethodCallExpression { Method.Name: "op_Implicit", Arguments: [{ Type.IsArray: true } array] } => array,
            UnaryExpression { Method.Name: "op_Implicit", Operand: { Type.IsArray: true } array } => array,
            _ => new None(typeof(Expression))
        };
#pragma warning restore STRICT1022

    /// <summary>Piece, computed to a constant.</summary>
    // Interpreting takes 1.4 µs, compiling 28 µs.
    private static Piece Value(Piece piece) =>
        new(
            Clocked(
                Expression.Constant(
                    Expression
                        .Lambda<Func<object?>>(
                            Expression.Convert(piece.Expression, typeof(object))
                        ).Compile(preferInterpretation: true)(),
                    piece.Expression.Type
                )
            ),
            false
        );

    /// <summary>Constant, with every DateTime in it freed of its time zone.</summary>
    private static ConstantExpression Clocked(ConstantExpression evaluated) =>
        // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
        evaluated.Value switch
        {
            DateTime instant => Expression.Constant(
                Unzoned(instant),
                evaluated.Type
            ),
            DateTime[] instants => Expression.Constant(
                instants.Select(Unzoned)
                    .ToArray(),
                evaluated.Type
            ),
            List<DateTime> instants => Expression.Constant(
                instants.ConvertAll(Unzoned),
                evaluated.Type
            ),
            HashSet<DateTime> instants => Expression.Constant(
                instants.Select(Unzoned)
                    .ToHashSet(),
                evaluated.Type
            ),
            _ => evaluated
        };
#pragma warning restore STRICT1022

    private static DateTime Unzoned(DateTime instant) => DateTime.SpecifyKind(instant, DateTimeKind.Unspecified);

    private static Piece Rebuilt(UnaryExpression unary)
    {
        var operand = Restated(unary.Operand);
        return new Piece(
            unary.Update(operand.Expression),
            operand.NamesEntity
        );
    }

    private static Piece Rebuilt(BinaryExpression binary)
    {
        var left = Restated(binary.Left);
        var right = Restated(binary.Right);
        // The conversion goes back unchanged. It is null if the node has none.
        return new Piece(
            binary.Update(left.Expression, binary.Conversion, right.Expression),
            left.NamesEntity || right.NamesEntity
        );
    }

    private static Piece Rebuilt(MemberExpression member)
    {
        // .NET marks a static member with a null holder.
        return member.Expression is { } holder
            ? Rebuilt(
                member,
                Restated(holder)
            )
            : new Piece(member, false);
    }

    private static Piece Rebuilt(MemberExpression member, Piece holder) =>
        new(
            member.Update(holder.Expression),
            holder.NamesEntity
        );

    private static Piece Rebuilt(MethodCallExpression call)
    {
        var arguments = call.Arguments.Select(Restated)
            .ToList();
        // .NET marks a static call with a null instance.
        return call.Object is { } instance
            ? Rebuilt(
                call,
                Restated(instance),
                arguments
            )
            : new Piece(
                call.Update(
                    call.Object,
                    Expressions(arguments)
                ),
                arguments.Any(argument => argument.NamesEntity)
            );
    }

    private static Piece Rebuilt(MethodCallExpression call, Piece instance, IReadOnlyCollection<Piece> arguments) =>
        new(
            call.Update(
                instance.Expression,
                Expressions(arguments)
            ),
            instance.NamesEntity || arguments.Any(argument => argument.NamesEntity)
        );

    private static Piece Rebuilt(ConditionalExpression choice)
    {
        var test = Restated(choice.Test);
        var whenMet = Restated(choice.IfTrue);
        var whenUnmet = Restated(choice.IfFalse);
        return new Piece(
            choice.Update(test.Expression, whenMet.Expression, whenUnmet.Expression),
            test.NamesEntity || whenMet.NamesEntity || whenUnmet.NamesEntity
        );
    }

    private static Piece Rebuilt(InvocationExpression invocation)
    {
        var invokedPiece = Restated(invocation.Expression);
        var arguments = invocation.Arguments.Select(Restated)
            .ToList();
        return new Piece(
            invocation.Update(
                invokedPiece.Expression,
                Expressions(arguments)
            ),
            invokedPiece.NamesEntity || arguments.Any(argument => argument.NamesEntity)
        );
    }

    private static Piece Rebuilt(NewExpression construction)
    {
        var arguments = construction.Arguments.Select(Restated)
            .ToList();
        return new Piece(
            construction.Update(
                Expressions(arguments)
            ),
            arguments.Any(argument => argument.NamesEntity)
        );
    }

    private static Piece Rebuilt(NewArrayExpression array)
    {
        var items = array.Expressions.Select(Restated)
            .ToList();
        return new Piece(
            array.Update(
                Expressions(items)
            ),
            items.Any(item => item.NamesEntity)
        );
    }

    private static Piece Rebuilt(TypeBinaryExpression test)
    {
        var operand = Restated(test.Expression);
        return new Piece(
            test.Update(operand.Expression),
            operand.NamesEntity
        );
    }

    /// <summary>Lambda inside the condition, its own parameters count as the entity.</summary>
    private static Piece Rebuilt(LambdaExpression lambda)
    {
        var body = Restated(lambda.Body);
        return new Piece(
            Expression.Lambda(lambda.Type, body.Expression, lambda.Parameters),
            body.NamesEntity
        );
    }

    private static IEnumerable<Expression> Expressions(IEnumerable<Piece> pieces) =>
        pieces.Select(piece => piece.Expression)
            .ToList();

    /// <summary>Piece of a condition, and whether it uses the entity.</summary>
    private readonly record struct Piece(Expression Expression, bool NamesEntity);
}
