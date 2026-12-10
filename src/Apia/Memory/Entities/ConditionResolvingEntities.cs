using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>
/// Read access to the entities of type T that hands the backend every condition with its values evaluated.
/// </summary>
public sealed class ConditionResolvingEntities<T>(IEntities<T> inner) : IEntities<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        inner.Matching(
            conditions.Select(condition =>
                new HoldsByValue(condition)
                    .Statement()
            )
                .ToArray()
        );

    /// <summary>
    /// A condition whose every piece free of the entity stands as the value it evaluates to, times without a zone,
    /// so every backend reads values alike; <c>post.CreatedAt &gt; DateTime.UtcNow</c> names one instant per read.
    /// </summary>
    private sealed class HoldsByValue(Expression<Func<T, bool>> condition) : ConditionEnvelope<T>(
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
                NewExpression made => Valued(
                    Rebuilt(made)
                ),
                NewArrayExpression array => Valued(
                    Rebuilt(array)
                ),
                TypeBinaryExpression asked => Valued(
                    Rebuilt(asked)
                ),
                LambdaExpression lambda => Rebuilt(lambda),
                _ => new Piece(node, true),
            };

        /// <summary>The piece as a backend is handed it: evaluated where it is free of parameters, as it stands where it names one.</summary>
        private static Piece Valued(Piece piece) =>
            piece.NamesEntity || piece.Expression is ConstantExpression
                ? piece
                : Value(piece);

        /// <summary>That piece as the value it evaluates to, typed as the piece it replaces; interpreted, measured at 1,4 µs against 28 µs compiled.</summary>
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

        /// <summary>That value with its time zone dropped where it is a DateTime, and as it is otherwise.</summary>
        private static object? Clocked(object? evaluated) =>
            evaluated is DateTime instant
                ? DateTime.SpecifyKind(instant, DateTimeKind.Unspecified)
                : evaluated;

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
            var named = arguments.Any(argument => argument.NamesEntity);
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
                    named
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
            var asked = Restated(choice.Test);
            var met = Restated(choice.IfTrue);
            var unmet = Restated(choice.IfFalse);
            return new Piece(
                choice.Update(asked.Expression, met.Expression, unmet.Expression),
                asked.NamesEntity || met.NamesEntity || unmet.NamesEntity
            );
        }

        private static Piece Rebuilt(InvocationExpression invocation)
        {
            var invoked = Restated(invocation.Expression);
            var arguments = invocation.Arguments.Select(Restated)
                .ToList();
            return new Piece(
                invocation.Update(
                    invoked.Expression,
                    Expressions(arguments)
                ),
                invoked.NamesEntity || arguments.Any(argument => argument.NamesEntity)
            );
        }

        private static Piece Rebuilt(NewExpression made)
        {
            var arguments = made.Arguments.Select(Restated)
                .ToList();
            return new Piece(
                made.Update(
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

        private static Piece Rebuilt(TypeBinaryExpression asked)
        {
            var tested = Restated(asked.Expression);
            return new Piece(
                asked.Update(tested.Expression),
                tested.NamesEntity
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

        /// <summary>A piece of a condition as it now stands, and whether it names a parameter, which leaves it for the backend to translate.</summary>
        private readonly record struct Piece(Expression Expression, bool NamesEntity);
    }
}
