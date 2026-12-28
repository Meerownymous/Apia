using System.Linq.Expressions;
using Apia.Null;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>
/// Condition that keeps one <c>DateTime.UtcNow</c> for the whole read.
/// </summary>
public sealed class ValueResolvingCondition<T>(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
    () =>
        WithBody(
            condition,
            WithValuesResolved(condition.Body).Expression
        )
)
{
    private static Expression<Func<T, bool>> WithBody(Expression<Func<T, bool>> condition, Expression body) =>
        body == condition.Body
            ? condition
            : Expression.Lambda<Func<T, bool>>(body, condition.Parameters);

    private static Piece WithValuesResolved(Expression node) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        // A node of unknown shape stays and counts as one that uses the entity.
        node switch
        {
            ParameterExpression => new Piece(node, true),
            ConstantExpression => new Piece(node, false),
            UnaryExpression unary => EvaluatedUnlessEntity(
                Rebuilt(unary)
            ),
            BinaryExpression binary => EvaluatedUnlessEntity(
                Rebuilt(binary)
            ),
            MemberExpression member => EvaluatedUnlessEntity(
                Rebuilt(member)
            ),
            MethodCallExpression call when SearchesASpan(call) => WithValuesResolved(
                SearchInArray(call)
            ),
            MethodCallExpression call => EvaluatedUnlessEntity(
                Rebuilt(call)
            ),
            ConditionalExpression choice => EvaluatedUnlessEntity(
                Rebuilt(choice)
            ),
            InvocationExpression invocation => EvaluatedUnlessEntity(
                Rebuilt(invocation)
            ),
            NewExpression construction => EvaluatedUnlessEntity(
                Rebuilt(construction)
            ),
            NewArrayExpression array => EvaluatedUnlessEntity(
                Rebuilt(array)
            ),
            TypeBinaryExpression test => EvaluatedUnlessEntity(
                Rebuilt(test)
            ),
            LambdaExpression lambda => Rebuilt(lambda),
            _ => new Piece(node, true),
        };
#pragma warning restore STRICT1022

    private static Piece EvaluatedUnlessEntity(Piece piece) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        // A span stays, for a constant cannot hold one.
        piece.NamesEntity || piece.Expression is ConstantExpression || piece.Expression.Type.IsByRefLike
            ? piece
            : EvaluatedConstant(piece);
#pragma warning restore STRICT1022

    private static bool SearchesASpan(MethodCallExpression call) =>
        // C# 14 writes this search for the Contains of an array.
        call.Method.DeclaringType == typeof(MemoryExtensions)
            && call.Method.Name == "Contains"
            && call.Arguments.Count == 2
            && ArrayBehindSpan(call.Arguments[0])
                .Match(_ => true, _ => false);

    private static Expression SearchInArray(MethodCallExpression call) =>
        // C# 13 wrote the search in the array itself.
        ArrayBehindSpan(call.Arguments[0])
            .Match<Expression>(
                array =>
                    Expression.Call(
                        typeof(Enumerable),
                        nameof(Enumerable.Contains),
                        [
                            // .NET gives null for a type that is no array, and ArrayBehindSpan gives only arrays.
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

    private static OneOf<Expression, None> ArrayBehindSpan(Expression piece) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        piece switch
        {
            MethodCallExpression { Method.Name: "op_Implicit", Arguments: [{ Type.IsArray: true } array] } => array,
            UnaryExpression { Method.Name: "op_Implicit", Operand: { Type.IsArray: true } array } => array,
            _ => new None(typeof(Expression))
        };
#pragma warning restore STRICT1022

    private static Piece EvaluatedConstant(Piece piece) =>
        // Interpreting takes 1.4 µs, compiling 28 µs.
        new(
            WithoutTimeZones(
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

    private static ConstantExpression WithoutTimeZones(ConstantExpression evaluated) =>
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
        var operand = WithValuesResolved(unary.Operand);
        return new Piece(
            unary.Update(operand.Expression),
            operand.NamesEntity
        );
    }

    private static Piece Rebuilt(BinaryExpression binary)
    {
        var left = WithValuesResolved(binary.Left);
        var right = WithValuesResolved(binary.Right);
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
                WithValuesResolved(holder)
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
        var arguments = call.Arguments.Select(WithValuesResolved)
            .ToList();
        // .NET marks a static call with a null instance.
        return call.Object is { } instance
            ? Rebuilt(
                call,
                WithValuesResolved(instance),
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
        var test = WithValuesResolved(choice.Test);
        var whenMet = WithValuesResolved(choice.IfTrue);
        var whenUnmet = WithValuesResolved(choice.IfFalse);
        return new Piece(
            choice.Update(test.Expression, whenMet.Expression, whenUnmet.Expression),
            test.NamesEntity || whenMet.NamesEntity || whenUnmet.NamesEntity
        );
    }

    private static Piece Rebuilt(InvocationExpression invocation)
    {
        var invokedPiece = WithValuesResolved(invocation.Expression);
        var arguments = invocation.Arguments.Select(WithValuesResolved)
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
        var arguments = construction.Arguments.Select(WithValuesResolved)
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
        var items = array.Expressions.Select(WithValuesResolved)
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
        var operand = WithValuesResolved(test.Expression);
        return new Piece(
            test.Update(operand.Expression),
            operand.NamesEntity
        );
    }

    private static Piece Rebuilt(LambdaExpression lambda)
    {
        var body = WithValuesResolved(lambda.Body);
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
