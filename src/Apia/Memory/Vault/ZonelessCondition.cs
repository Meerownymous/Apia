using System.Linq.Expressions;

namespace Apia.Memory.Vault;

/// <summary>
/// A condition whose instants name no time zone: every time in it the entity read is not named in is
/// restated as the clock time it stands for.
/// <para>
/// A DateTime compares by its clock, in process and in a file alike, so dropping the kind changes no
/// answer there. On Postgres it is the difference between an answer and none:
/// Marten stores a DateTime as a timestamp without a time zone and Npgsql refuses to compare one
/// against an instant that says it is UTC, which left a condition over a UTC time answering in RAM and
/// from a file and throwing on Postgres — see
/// docs/adr/0015-a-conditions-times-reach-a-backend-without-a-zone.md.
/// </para>
/// </summary>
public sealed class ZonelessCondition<T>(Expression<Func<T, bool>> condition) : ICondition<T>
{
    public Expression<Func<T, bool>> Statement() => Stated(Restated(condition.Body).Expression);

    /// <summary>
    /// The condition carrying that body, and the condition itself where the body is the one it came
    /// with: a condition naming no time is handed on as it was written.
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
            ConstantExpression => Clocked(new Piece(node, false)),
            UnaryExpression unary => Clocked(Rebuilt(unary)),
            BinaryExpression binary => Clocked(Rebuilt(binary)),
            MemberExpression member => Clocked(Rebuilt(member)),
            MethodCallExpression call => Clocked(Rebuilt(call)),
            ConditionalExpression choice => Clocked(Rebuilt(choice)),
            InvocationExpression invocation => Clocked(Rebuilt(invocation)),
            NewExpression made => Clocked(Rebuilt(made)),
            NewArrayExpression array => Clocked(Rebuilt(array)),
            TypeBinaryExpression asked => Clocked(Rebuilt(asked)),
            LambdaExpression lambda => Rebuilt(lambda),
            _ => new Piece(node, true),
        };

    /// <summary>
    /// The piece as a backend is handed it: a time that stands on its own restated as the clock time it
    /// is, and every other piece as it stands.
    /// </summary>
    private static Piece Clocked(Piece piece)
        => piece.NamesEntity || !Timed(piece.Expression.Type)
            ? piece
            : Clock(piece);

    private static bool Timed(Type type) => type == typeof(DateTime) || type == typeof(DateTime?);

    /// <summary>
    /// That piece as the clock time it evaluates to, typed as the piece it replaces. A time that
    /// evaluates to none is left as it stands: there is no zone in it for a backend to refuse.
    /// <para>
    /// The time is evaluated by interpretation, because it is asked for exactly once: emitting the IL
    /// for it took 28 µs against 1,4 µs interpreted, a cost every read carrying a time paid.
    /// </para>
    /// </summary>
    private static Piece Clock(Piece piece)
    {
        var evaluated = Expression
            .Lambda<Func<DateTime?>>(Expression.Convert(piece.Expression, typeof(DateTime?)))
            .Compile(preferInterpretation: true)();
        if (evaluated is not { } instant)
            return piece;
        var clock = Expression.Constant(DateTime.SpecifyKind(instant, DateTimeKind.Unspecified));
        return new Piece(
            piece.Expression.Type == typeof(DateTime) ? clock : Expression.Convert(clock, piece.Expression.Type),
            false);
    }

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
    /// A lambda inside the condition, its body restated. Its own parameters name entities of their own,
    /// so the lambda is counted as naming the entity and only the times within it are restated.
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

    /// <summary>A piece of a condition as it now stands, and whether the entity read is named in it.</summary>
    private readonly record struct Piece(Expression Expression, bool NamesEntity);
}
