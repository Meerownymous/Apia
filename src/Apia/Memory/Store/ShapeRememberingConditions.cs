using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace Apia.Memory.Store;

/// <summary>
/// Conditions kept once for each shape and handed their values at each call, interpreted first, compiled once much
/// used; searches ask a hash set.
/// </summary>
public sealed class ShapeRememberingConditions<T>(ConcurrentDictionary<string, Shape<T>> shapes)
    : ConditionsEnvelope<T>(condition => Compiled(shapes, condition))
{
    // Shapes come from the conditions written in code, so they are few; past this many a condition stands alone.
    private const int MAX_SHAPES = 1024;

    // Compiling a shape costs 200 to 1 300 µs on .NET 10, interpreting one test about 350 ns; a read that tests this
    // many waits for the compiling rather than interpret on.
    private const int TESTS_BEFORE_COMPILING = 2048;

    /// <summary>Conditions kept once for each shape, none kept yet.</summary>
    public ShapeRememberingConditions() : this(new ConcurrentDictionary<string, Shape<T>>()) { }

    /// <summary>The condition as a delegate, by the shape kept for it.</summary>
    private static Func<T, bool> Compiled(ConcurrentDictionary<string, Shape<T>> shapes, Expression<Func<T, bool>> condition)
    {
        var key = new StringBuilder();
        var lifted = new List<Lifted>();
        var refusal = new StrongBox<bool>(false);
        new ShapeNotingVisitor(
            key,
            lifted,
            new Dictionary<ParameterExpression, int>(),
            refusal
        ).Visit(condition);
        return refusal.Value
            ? condition.Compile()
            : Tested(
                Shaped(
                    shapes,
                    condition,
                    key.ToString(),
                    lifted
                ),
                lifted
            );
    }

    /// <summary>The test by the shape, handed the values of the condition.</summary>
    private static Func<T, bool> Tested(Shape<T> shape, IEnumerable<Lifted> lifted)
    {
        var values = shape.ValuesAsReady(
            lifted.Select(each => each.Constant.Value)
                .ToArray()
        );
        return entity => shape.Current.Value(values, entity);
    }

    /// <summary>The shape of the condition, kept where there is room for it.</summary>
    private static Shape<T> Shaped(
        ConcurrentDictionary<string, Shape<T>> shapes,
        Expression<Func<T, bool>> condition,
        string key,
        IReadOnlyList<Lifted> lifted
    ) =>
        shapes.TryGetValue(key, out var shaped)
            ? shaped
            : shapes.Count < MAX_SHAPES
                ? shapes.GetOrAdd(key, _ => NewShape(condition, lifted))
                : NewShape(condition, lifted);

    /// <summary>
    /// The shape of the condition: its values made ready, and a test by them, interpreted until compiling pays.
    /// </summary>
    private static Shape<T> NewShape(Expression<Func<T, bool>> condition, IReadOnlyList<Lifted> lifted)
    {
        var values = Expression.Parameter(
            typeof(object[]),
            "values"
        );
        var prepared = lifted.Select((each, index) => Prepared(values, each, index))
            .ToList();
        var test = Expression.Lambda<Func<object?[], T, bool>>(
            new ConstantReplacingVisitor(
                lifted.Select((each, index) => Replacement(values, each, prepared[index], index))
                    .ToDictionary()
            ).Visit(condition.Body),
            [values, .. condition.Parameters]
        );
        var compiled = new Lazy<Func<object?[], T, bool>>(() => test.Compile());
        var current = new StrongBox<Func<object?[], T, bool>>();
        current.Value = Counted(
            test.Compile(true),
            compiled,
            current,
            new StrongBox<int>(0)
        );
        // The compiling runs beside the first reads, which interpret until it is done.
        _ = Task.Run(() => Volatile.Write(ref current.Value, compiled.Value));
        return new Shape<T>(
            Expression.Lambda<Func<object?[], object?[]>>(
                Expression.NewArrayInit(
                    typeof(object),
                    prepared.Select(each => Expression.Convert(each, typeof(object)))
                ),
                values
            ).Compile(true),
            current
        );
    }

    /// <summary>The value in its place in the test, read from the values made ready.</summary>
    private static KeyValuePair<ConstantExpression, Expression> Replacement(
        ParameterExpression values,
        Lifted lifted,
        Expression prepared,
        int index
    ) =>
        KeyValuePair.Create<ConstantExpression, Expression>(
            lifted.Constant,
            Expression.Convert(
                Expression.ArrayIndex(
                    values,
                    Expression.Constant(index)
                ),
                prepared.Type
            )
        );

    /// <summary>
    /// The interpreted test, which waits for the compiled one and puts it in its place once it has tested enough
    /// entities.
    /// </summary>
    private static Func<object?[], T, bool> Counted(
        Func<object?[], T, bool> interpreted,
        Lazy<Func<object?[], T, bool>> compiled,
        StrongBox<Func<object?[], T, bool>> current,
        StrongBox<int> tests
    ) =>
        (values, entity) =>
        {
            if (Interlocked.Increment(ref tests.Value) == TESTS_BEFORE_COMPILING)
                Volatile.Write(ref current.Value, compiled.Value);
            return interpreted(values, entity);
        };

    /// <summary>One value made ready for the test, a hash set where the value is searched.</summary>
    private static Expression Prepared(ParameterExpression values, Lifted lifted, int index)
    {
        var value = Expression.Convert(
            Expression.ArrayIndex(
                values,
                Expression.Constant(index)
            ),
            lifted.Constant.Type
        );
        return lifted.Searched
            ? Expression.Call(
                typeof(Enumerable),
                nameof(Enumerable.ToHashSet),
                [
                    Element(lifted.Constant.Type)
                ],
                value
            )
            : value;
    }

    /// <summary>What an array or a list holds.</summary>
    private static Type Element(Type collection) =>
        // System.Type answers null for the element of what is no array.
#pragma warning disable STRICT1016
        collection.GetElementType() switch
        {
            null => collection.GetGenericArguments()[0],
            var element => element
        };
#pragma warning restore STRICT1016

    /// <summary>
    /// Whether this call asks an array or a list of values for an item, the way a hash set answers alike.
    /// </summary>
    // C# 14 binds a search through an array to MemoryExtensions.Contains over the array as a span.
    private static bool SearchesValues(MethodCallExpression call) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        call.Method.Name == nameof(Enumerable.Contains)
            && (
                call.Method.DeclaringType == typeof(Enumerable)
                    && call.Arguments is [ConstantExpression { Type: var collection }, _]
                    && (IsArray(collection) || IsList(collection))
                || call.Method.DeclaringType == typeof(MemoryExtensions)
                    && call.Arguments is [MethodCallExpression { Method.Name: "op_Implicit", Arguments: [ConstantExpression { Type: var spanned }] }, _]
                    && IsArray(spanned)
                || call.Object is ConstantExpression { Type: var list }
                    && IsList(list)
                    && call.Arguments.Count == 1
            );
#pragma warning restore STRICT1022

    /// <summary>The values a search goes through.</summary>
    private static ConstantExpression SearchedValues(MethodCallExpression call) =>
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1021, STRICT1022
        call.Object is ConstantExpression list
            ? list
            : call.Arguments[0] is MethodCallExpression spanning
                ? (ConstantExpression)spanning.Arguments[0]
                : (ConstantExpression)call.Arguments[0];
#pragma warning restore STRICT1021, STRICT1022

    /// <summary>The item a search looks for.</summary>
    private static Expression SoughtItem(MethodCallExpression call) => call.Arguments[^1];

    private static bool IsArray(Type collection) => collection.IsArray && collection.GetArrayRank() == 1;

    private static bool IsList(Type collection) =>
        collection.IsGenericType && collection.GetGenericTypeDefinition() == typeof(List<>);

    /// <summary>A value of the condition, taken out of its shape, and whether a hash set answers the search in it.</summary>
    private readonly record struct Lifted(ConstantExpression Constant, bool Searched);

    /// <summary>
    /// A visitor that notes the shape of a condition in the given key and its values in order; a node it cannot key
    /// refuses.
    /// </summary>
    // System.Linq.Expressions walks a tree through a class derived from its own.
#pragma warning disable STRICT1003
    private sealed class ShapeNotingVisitor(
        StringBuilder key,
        List<Lifted> lifted,
        Dictionary<ParameterExpression, int> parameters,
        StrongBox<bool> refusal
    ) : ExpressionVisitor
#pragma warning restore STRICT1003
    {
        public override Expression? Visit(Expression? node)
        {
            // The interpreter cannot hold a span.
            refusal.Value = refusal.Value || node is { } present && (!Keyed(present) || present.Type.IsByRefLike);
            return refusal.Value ? node : base.Visit(node);
        }

        protected override Expression VisitLambda<TDelegate>(Expression<TDelegate> node)
        {
            key.Append("L(");
            NoteKind(node.Type);
            foreach (var parameter in node.Parameters)
            {
                parameters.TryAdd(
                    parameter,
                    parameters.Count
                );
                NoteKind(parameter.Type);
            }
            Visit(node.Body);
            key.Append(')');
            return node;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            refusal.Value = refusal.Value || !parameters.ContainsKey(node);
            key.Append('P')
                .Append(
                    parameters.GetValueOrDefault(node)
                ).Append(';');
            return node;
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            Lift(node, false);
            key.Append('C');
            NoteKind(node.Type);
            return node;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            key.Append("M(");
            NoteMember(node.Member);
            NoteKind(node.Type);
            if (node.Expression is { } holder)
                Visit(holder);
            key.Append(')');
            return node;
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            var searches = SearchesValues(node);
            key.Append(
                searches ? "S(" : "K("
            );
            NoteMember(node.Method);
            foreach (var argument in node.Method.GetGenericArguments())
                NoteKind(argument);
            if (searches)
                Lift(
                    SearchedValues(node),
                    true
                );
            foreach (var part in
                searches
                    ? [
                        SoughtItem(node)
                    ]
                    : KeyedParts(node)
            )
                Visit(part);
            key.Append(')');
            return node;
        }

        protected override Expression VisitUnary(UnaryExpression node)
        {
            key.Append("U(")
                .Append((int)node.NodeType)
                .Append(';');
            NoteKind(node.Type);
            if (node.Method is { } method)
                NoteMember(method);
            Visit(node.Operand);
            key.Append(')');
            return node;
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            refusal.Value = refusal.Value || node.Conversion is { };
            key.Append("B(")
                .Append((int)node.NodeType)
                .Append(node.IsLiftedToNull ? "N;" : ";");
            NoteKind(node.Type);
            if (node.Method is { } method)
                NoteMember(method);
            Visit(node.Left);
            Visit(node.Right);
            key.Append(')');
            return node;
        }

        protected override Expression VisitConditional(ConditionalExpression node)
        {
            key.Append("Q(");
            NoteKind(node.Type);
            Visit(node.Test);
            Visit(node.IfTrue);
            Visit(node.IfFalse);
            key.Append(')');
            return node;
        }

        protected override Expression VisitTypeBinary(TypeBinaryExpression node)
        {
            key.Append("T(")
                .Append((int)node.NodeType)
                .Append(';');
            NoteKind(node.TypeOperand);
            Visit(node.Expression);
            key.Append(')');
            return node;
        }

        /// <summary>Notes the value; a constant met twice refuses, for its two places would share one variable.</summary>
        private void Lift(ConstantExpression constant, bool searched)
        {
            refusal.Value = refusal.Value || lifted.Any(each => each.Constant == constant);
            lifted.Add(
                new Lifted(constant, searched)
            );
        }

        /// <summary>Notes the kind of a value in the key.</summary>
        private void NoteKind(Type kind) =>
            key.Append(kind.TypeHandle.Value)
                .Append(';');

        /// <summary>Notes the member in the key, by its holder and its token.</summary>
        private void NoteMember(MemberInfo member)
        {
            if (member.DeclaringType is { } holder)
                NoteKind(holder);
            key.Append(member.MetadataToken)
                .Append(';');
        }

        /// <summary>The instance the call goes to, where it has one, and its arguments.</summary>
        private static IEnumerable<Expression> KeyedParts(MethodCallExpression call) =>
            (call.Object is { } instance ? [instance] : Array.Empty<Expression>()).Concat(call.Arguments);

        /// <summary>Whether the key tells this node apart from every other shape.</summary>
        private static bool Keyed(Expression node) =>
            node.NodeType is ExpressionType.Lambda
                or ExpressionType.Parameter
                or ExpressionType.Constant
                or ExpressionType.MemberAccess
                or ExpressionType.Call
                or ExpressionType.Conditional
                or ExpressionType.TypeIs
                or ExpressionType.TypeEqual
                or ExpressionType.Not
                or ExpressionType.Negate
                or ExpressionType.Convert
                or ExpressionType.ConvertChecked
                or ExpressionType.TypeAs
                or ExpressionType.ArrayLength
                or ExpressionType.Equal
                or ExpressionType.NotEqual
                or ExpressionType.LessThan
                or ExpressionType.LessThanOrEqual
                or ExpressionType.GreaterThan
                or ExpressionType.GreaterThanOrEqual
                or ExpressionType.AndAlso
                or ExpressionType.OrElse
                or ExpressionType.And
                or ExpressionType.Or
                or ExpressionType.ExclusiveOr
                or ExpressionType.Add
                or ExpressionType.Subtract
                or ExpressionType.Multiply
                or ExpressionType.Divide
                or ExpressionType.Modulo
                or ExpressionType.ArrayIndex
                or ExpressionType.Coalesce;
    }

    /// <summary>
    /// A visitor that puts the given expression in place of each value, and a hash set's search in place of a search.
    /// </summary>
    // System.Linq.Expressions rewrites a tree through a class derived from its own.
#pragma warning disable STRICT1003
    private sealed class ConstantReplacingVisitor(IReadOnlyDictionary<ConstantExpression, Expression> replacements)
        : ExpressionVisitor
#pragma warning restore STRICT1003
    {
        protected override Expression VisitConstant(ConstantExpression node) =>
            replacements.TryGetValue(node, out var replacement) ? replacement : node;

        protected override Expression VisitMethodCall(MethodCallExpression node) =>
            SearchesValues(node) && replacements.TryGetValue(
                SearchedValues(node),
                out var set
            )
                ? Expression.Call(
                    set,
                    nameof(HashSet<object>.Contains),
                    [],
                    Visit(
                        SoughtItem(node)
                    )
                )
                : base.VisitMethodCall(node);
    }
}

/// <summary>
/// A shape of condition: what makes its values ready, and the test of an entity by them as it stands now.
/// </summary>
public sealed record Shape<T>(Func<object?[], object?[]> ValuesAsReady, StrongBox<Func<object?[], T, bool>> Current);
