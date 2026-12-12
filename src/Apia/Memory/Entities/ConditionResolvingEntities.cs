using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>The given entities, read by conditions whose values are evaluated beforehand.</summary>
public sealed class ConditionResolvingEntities<T>(IEntities<T> inner) : IEntities<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        inner.Matching(
            conditions.Select(condition =>
                new ValueResolvingCondition(condition)
                    .Statement()
            )
                .ToArray()
        );

    /// <summary>
    /// A condition whose every piece free of the entity stands as the value it evaluates to, times without a zone;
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

        /// <summary>The piece of a condition this node now is; a node of any other shape stays as it stands and counts as naming the entity.</summary>
        private static Piece Restated(Expression node) =>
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

        /// <summary>The piece, evaluated where it is free of parameters and as it stands where it names one.</summary>
        private static Piece Valued(Piece piece) =>
            piece.NamesEntity || piece.Expression is ConstantExpression
                ? piece
                : Value(piece);

        /// <summary>That piece as the value it evaluates to, typed as the piece it replaces.</summary>
        // Interpreting takes 1,4 µs, where compiling takes 28 µs.
        private static Piece Value(Piece piece) =>
            new(
                Expression.Constant(
                    Clocked(
                        Expression
                            .Lambda<Func<object?>>(
                                Expression.Convert(piece.Expression, typeof(object))
                            )
                            .Compile(preferInterpretation: true)()
                    ),
                    piece.Expression.Type
                ),
                false
            );

        /// <summary>That value with the time zone dropped from every DateTime it is or holds, and as it is otherwise.</summary>
        private static object? Clocked(object? evaluated) =>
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

        /// <summary>A lambda inside the condition with its body restated; its own parameters count as naming the entity.</summary>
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
