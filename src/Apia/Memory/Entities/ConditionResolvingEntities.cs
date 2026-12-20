using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>The given entities, read by conditions whose values are evaluated beforehand.</summary>
public sealed class ConditionResolvingEntities<T>(IEntities<T> inner)
    : EntitiesEnvelope<T>(
        inner.Entity,
        inner.All,
        conditions =>
            inner.Matching(
                conditions.Select(condition =>
                    new ValueResolvingCondition(condition)
                        .Statement()
                ).ToArray()
            )
    )
{
    /// <summary>
    /// A condition whose every piece free of the entity is the value it evaluates to;
    /// <c>post.CreatedAt &gt; DateTime.UtcNow</c> names one instant per read.
    /// </summary>
    private sealed class ValueResolvingCondition(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
        () =>
            Stated(
                condition,
                Restated(condition.Body).Expression
            )
    )
    {
        /// <summary>The condition carrying that body, or the original condition where the body is unchanged.</summary>
        private static Expression<Func<T, bool>> Stated(Expression<Func<T, bool>> condition, Expression body) =>
            body == condition.Body
                ? condition
                : Expression.Lambda<Func<T, bool>>(body, condition.Parameters);

        /// <summary>
        /// The piece of a condition this node now is; a node of any other shape stays as it is and counts as naming the
        /// entity.
        /// </summary>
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

        /// <summary>The piece, evaluated where it is free of parameters; one naming a parameter, or a span, stays.</summary>
        private static Piece Valued(Piece piece) =>
            // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
            piece.NamesEntity || piece.Expression is ConstantExpression || piece.Expression.Type.IsByRefLike
                ? piece
                : Value(piece);
#pragma warning restore STRICT1022

        /// <summary>Whether this call is the span search C# 14 writes for the Contains of an array.</summary>
        private static bool SearchesASpan(MethodCallExpression call) =>
            call.Method.DeclaringType == typeof(MemoryExtensions)
                && call.Method.Name == "Contains"
                && call.Arguments.Count == 2
                && SpannedArray(call.Arguments[0])
                    .Match(_ => true, _ => false);

        /// <summary>The containment test over the array a span search reads, as C# 13 wrote it.</summary>
        private static Expression Enumerated(MethodCallExpression call) =>
            SpannedArray(call.Arguments[0])
                .Match<Expression>(
                    array => Expression.Call(
                        typeof(Enumerable),
                        nameof(Enumerable.Contains),
                        // .NET answers null for what is no array, and SpannedArray hands over arrays alone.
#pragma warning disable STRICT1024
                        [array.Type.GetElementType()!],
#pragma warning restore STRICT1024
                        array,
                        call.Arguments[1]
                    ),
                    _ => call
                );

        /// <summary>The array this piece takes as a span, or <see cref="None"/> where it is no such conversion.</summary>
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

        /// <summary>That piece as the value it evaluates to, typed as the piece it replaces.</summary>
        // Interpreting takes 1,4 µs, where compiling takes 28 µs.
        private static Piece Value(Piece piece) =>
            new(
                Expression.Constant(
                    Clocked(
                        Expression
                            .Lambda<Func<object?>>(
                                Expression.Convert(piece.Expression, typeof(object))
                            ).Compile(preferInterpretation: true)()
                    ),
                    piece.Expression.Type
                ),
                false
            );

        /// <summary>That value, the time zone dropped from every DateTime it is or holds.</summary>
        private static object? Clocked(object? evaluated) =>
            // The value comes as an object, so its class alone tells what it is.
#pragma warning disable STRICT1022
            evaluated switch
            {
                DateTime instant => Unzoned(instant),
                DateTime[] instants => instants.Select(Unzoned)
                    .ToArray(),
                List<DateTime> instants => instants.ConvertAll(Unzoned),
                HashSet<DateTime> instants => instants.Select(Unzoned)
                    .ToHashSet(),
                _ => evaluated
            };
#pragma warning restore STRICT1022

        /// <summary>The clock time of the instant, without a zone.</summary>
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
            // The node's conversion goes back as it came, the BCL's null included.
            return new Piece(
                binary.Update(left.Expression, binary.Conversion, right.Expression),
                left.NamesEntity || right.NamesEntity
            );
        }

        private static Piece Rebuilt(MemberExpression member)
        {
            // The BCL marks a static member with a null holder.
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
            // The BCL marks a static call with a null instance.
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

        /// <summary>
        /// A lambda inside the condition with its body restated; its own parameters count as naming the entity.
        /// </summary>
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

        /// <summary>A piece of a condition as it now stands, and whether it names a parameter.</summary>
        private readonly record struct Piece(Expression Expression, bool NamesEntity);
    }
}
