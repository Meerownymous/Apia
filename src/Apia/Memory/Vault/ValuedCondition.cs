using System.Linq.Expressions;

namespace Apia.Memory.Vault;

/// <summary>
/// A condition in which every piece the entity read is not named in stands as the value it evaluates
/// to, and every time among those values names no time zone.
/// <para>
/// A backend is handed a condition to translate, and what it does with a piece it cannot read as a
/// value of its own is its own business: Marten parses an array written out in the condition and
/// refuses a containment test over it, where RAM and a file answer that test from the array.
/// Evaluating every value before the read is what makes "a piece the entity is not named in is a
/// value" true of all three, and it is what Apia's condition language is read off — see
/// <see cref="TranslatableCondition{T}"/> and
/// docs/adr/0016-a-condition-reaches-a-backend-as-members-and-values.md.
/// </para>
/// <para>
/// A DateTime compares by its clock, in process and in a file alike, so dropping the kind changes no
/// answer there. On Postgres it is the difference between an answer and none:
/// Marten stores a DateTime as a timestamp without a time zone and Npgsql refuses to compare one
/// against an instant that says it is UTC, which left a condition over a UTC time answering in RAM and
/// from a file and throwing on Postgres — see
/// docs/adr/0015-a-conditions-times-reach-a-backend-without-a-zone.md.
/// </para>
/// </summary>
public sealed class ValuedCondition<T>(Expression<Func<T, bool>> condition) : ICondition<T>
{
    public Expression<Func<T, bool>> Statement() => Stated(Restated(condition.Body).Expression);

    /// <summary>
    /// The condition carrying that body, and the condition itself where the body is the one it came
    /// with: a condition holding nothing to evaluate is handed on as it was written.
    /// </summary>
    private Expression<Func<T, bool>> Stated(Expression body)
        => body == condition.Body
            ? condition
            : Expression.Lambda<Func<T, bool>>(body, condition.Parameters);

    /// <summary>
    /// The piece of a condition this node now is. A node of a shape a condition written as a C# lambda
    /// cannot hold is left as it stands and counted as naming the entity, so that it is never evaluated
    /// here.
    /// </summary>
    private static Piece Restated(Expression node)
        => node switch
        {
            ParameterExpression => new Piece(node, true),
            ConstantExpression => new Piece(node, false),
            UnaryExpression unary => Valued(Rebuilt(unary)),
            BinaryExpression binary => Valued(Rebuilt(binary)),
            MemberExpression member => Valued(Rebuilt(member)),
            MethodCallExpression call => Valued(Rebuilt(call)),
            ConditionalExpression choice => Valued(Rebuilt(choice)),
            InvocationExpression invocation => Valued(Rebuilt(invocation)),
            NewExpression made => Valued(Rebuilt(made)),
            NewArrayExpression array => Valued(Rebuilt(array)),
            TypeBinaryExpression asked => Valued(Rebuilt(asked)),
            LambdaExpression lambda => Rebuilt(lambda),
            _ => new Piece(node, true),
        };

    /// <summary>
    /// The piece as a backend is handed it: a piece the entity read is not named in as the value it
    /// evaluates to, and every piece the entity is named in as it stands. A piece that already stands
    /// as a value is left alone, which is what bounds the evaluating to the pieces above it.
    /// </summary>
    private static Piece Valued(Piece piece)
        => piece.NamesEntity || piece.Expression is ConstantExpression
            ? piece
            : Value(piece);

    /// <summary>
    /// That piece as the value it evaluates to, typed as the piece it replaces, and a time among those
    /// values as the clock time it stands for.
    /// <para>
    /// The value is evaluated by interpretation, because it is asked for exactly once: emitting the IL
    /// for it took 28 µs against 1,4 µs interpreted, a cost every read carrying a value paid.
    /// </para>
    /// </summary>
    private static Piece Value(Piece piece)
        => new(
            Expression.Constant(
                Clocked(
                    Expression
                        .Lambda<Func<object?>>(Expression.Convert(piece.Expression, typeof(object)))
                        .Compile(preferInterpretation: true)()),
                piece.Expression.Type),
            false);

    /// <summary>
    /// That value with its time zone dropped, where it is a time, and the value itself where it is
    /// anything else. A value that evaluates to none is left as it is: there is no zone in it for a
    /// backend to refuse.
    /// </summary>
    private static object? Clocked(object? evaluated)
        => evaluated is DateTime instant
            ? DateTime.SpecifyKind(instant, DateTimeKind.Unspecified)
            : evaluated;

    private static Piece Rebuilt(UnaryExpression unary)
    {
        var operand = Restated(unary.Operand);
        return new Piece(unary.Update(operand.Expression), operand.NamesEntity);
    }

    private static Piece Rebuilt(BinaryExpression binary)
    {
        var left = Restated(binary.Left);
        var right = Restated(binary.Right);
        // The conversion the node carries goes back as it came, the null a node without one carries
        // included: what a binary node holds there is the BCL's to say.
        return new Piece(
            binary.Update(left.Expression, binary.Conversion, right.Expression),
            left.NamesEntity || right.NamesEntity);
    }

    private static Piece Rebuilt(MemberExpression member)
    {
        // A static member is held by nothing, which the node says with a null.
        if (member.Expression is not { } holder)
            return new Piece(member, false);
        var held = Restated(holder);
        return new Piece(member.Update(held.Expression), held.NamesEntity);
    }

    private static Piece Rebuilt(MethodCallExpression call)
    {
        var arguments = call.Arguments.Select(Restated).ToList();
        var named = arguments.Any(argument => argument.NamesEntity);
        // A static call is made on nothing, which the node says with a null.
        if (call.Object is not { } instance)
            return new Piece(call.Update(call.Object, Expressions(arguments)), named);
        var called = Restated(instance);
        return new Piece(
            call.Update(called.Expression, Expressions(arguments)),
            named || called.NamesEntity);
    }

    private static Piece Rebuilt(ConditionalExpression choice)
    {
        var asked = Restated(choice.Test);
        var met = Restated(choice.IfTrue);
        var unmet = Restated(choice.IfFalse);
        return new Piece(
            choice.Update(asked.Expression, met.Expression, unmet.Expression),
            asked.NamesEntity || met.NamesEntity || unmet.NamesEntity);
    }

    private static Piece Rebuilt(InvocationExpression invocation)
    {
        var invoked = Restated(invocation.Expression);
        var arguments = invocation.Arguments.Select(Restated).ToList();
        return new Piece(
            invocation.Update(invoked.Expression, Expressions(arguments)),
            invoked.NamesEntity || arguments.Any(argument => argument.NamesEntity));
    }

    private static Piece Rebuilt(NewExpression made)
    {
        var arguments = made.Arguments.Select(Restated).ToList();
        return new Piece(made.Update(Expressions(arguments)), arguments.Any(argument => argument.NamesEntity));
    }

    private static Piece Rebuilt(NewArrayExpression array)
    {
        var items = array.Expressions.Select(Restated).ToList();
        return new Piece(array.Update(Expressions(items)), items.Any(item => item.NamesEntity));
    }

    private static Piece Rebuilt(TypeBinaryExpression asked)
    {
        var tested = Restated(asked.Expression);
        return new Piece(asked.Update(tested.Expression), tested.NamesEntity);
    }

    /// <summary>
    /// A lambda inside the condition, its body restated. Every parameter counts as naming the entity,
    /// its own included, because a piece holding a parameter bound elsewhere cannot be evaluated here.
    /// </summary>
    private static Piece Rebuilt(LambdaExpression lambda)
    {
        var body = Restated(lambda.Body);
        return new Piece(
            Expression.Lambda(lambda.Type, body.Expression, lambda.Parameters),
            body.NamesEntity);
    }

    private static IEnumerable<Expression> Expressions(IEnumerable<Piece> pieces)
        => pieces.Select(piece => piece.Expression).ToList();

    /// <summary>
    /// A piece of a condition as it now stands, and whether a parameter is named in it — the entity
    /// read, or a parameter of a lambda written inside the condition. Either one makes the piece one a
    /// backend has to translate, because evaluating it here has nothing to bind that parameter to.
    /// </summary>
    private readonly record struct Piece(Expression Expression, bool NamesEntity);
}
