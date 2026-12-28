using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Apia.Null;

namespace Apia.Memory.Store;

/// <summary>Conditions that remember each shape they have met.</summary>
// A shape is a condition without its values: post.AuthorId == ada and post.AuthorId == bob share one.
public sealed class ShapeRememberingConditions<T>(ConcurrentDictionary<string, Shape<T>> shapes)
    : ConditionsEnvelope<T>(condition => CompiledThroughShape(shapes, condition))
{
    // Shapes come from conditions in the code, so there are few. Past this number, a new shape is not kept.
    private const int MAX_SHAPES = 1024;

    // On .NET 10, compiling a shape takes 200 to 1,300 µs, and one interpreted test takes about 350 ns. After this many
    // tests, a read waits for the compiled test.
    private const int TESTS_BEFORE_COMPILING = 2048;

    public ShapeRememberingConditions() : this(new ConcurrentDictionary<string, Shape<T>>()) { }

    private static Func<T, bool> CompiledThroughShape(ConcurrentDictionary<string, Shape<T>> shapes, Expression<Func<T, bool>> condition)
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
            : TestWithValues(
                KeptShape(
                    shapes,
                    condition,
                    key.ToString(),
                    lifted
                ),
                lifted
            );
    }

    private static Func<T, bool> TestWithValues(Shape<T> shape, IEnumerable<Lifted> lifted)
    {
        var values = shape.ValuesAsReady(
            lifted.Select(each => each.Constant.Value)
                .OfType<object>()
                .ToArray()
        );
        var test = shape.Test();
        return entity => test(values, entity);
    }

    private static Shape<T> KeptShape(
        ConcurrentDictionary<string, Shape<T>> shapes,
        Expression<Func<T, bool>> condition,
        string key,
        IReadOnlyList<Lifted> lifted
    ) =>
        shapes.TryGetValue(key, out var shaped)
            ? shaped
            : shapes.Count < MAX_SHAPES
                ? shapes.GetOrAdd(key, _ => InterpretedShape(condition, lifted))
                : InterpretedShape(condition, lifted);

    private static Shape<T> InterpretedShape(Expression<Func<T, bool>> condition, IReadOnlyList<Lifted> lifted)
    {
        var values = Expression.Parameter(
            typeof(object[]),
            "values"
        );
        var prepared = lifted.Select((each, index) => PreparedValue(values, each, index))
            .ToList();
        var test = Expression.Lambda<Func<object[], T, bool>>(
            new ConstantReplacingVisitor(
                lifted.Select((each, index) => ReplacementByConstant(values, each, prepared[index], index))
                    .ToDictionary()
            ).Visit(condition.Body),
            [values, .. condition.Parameters]
        );
        var compiled = new Lazy<Func<object[], T, bool>>(() => test.Compile());
        var counted = InterpretedUntilFrequent(
            test.Compile(true),
            compiled,
            new StrongBox<int>(0)
        );
        // Compiling runs in the background, and reads use the interpreted test until it is done.
        _ = Task.Run(() => compiled.Value);
        return new Shape<T>(
            Expression.Lambda<Func<object[], object[]>>(
                Expression.NewArrayInit(
                    typeof(object),
                    prepared.Select(each => Expression.Convert(each, typeof(object)))
                ),
                values
            ).Compile(true),
            CompiledOnceReady(compiled, counted)
        );
    }

    private static KeyValuePair<ConstantExpression, Expression> ReplacementByConstant(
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

    private static Func<Func<object[], T, bool>> CompiledOnceReady(
        Lazy<Func<object[], T, bool>> compiled,
        Func<object[], T, bool> counted
    ) =>
        () => compiled.IsValueCreated ? compiled.Value : counted;

    private static Func<object[], T, bool> InterpretedUntilFrequent(
        Func<object[], T, bool> interpreted,
        Lazy<Func<object[], T, bool>> compiled,
        StrongBox<int> tests
    ) =>
        (values, entity) =>
            compiled.IsValueCreated || Interlocked.Increment(ref tests.Value) == TESTS_BEFORE_COMPILING
                ? compiled.Value(values, entity)
                : interpreted(values, entity);

    private static Expression PreparedValue(ParameterExpression values, Lifted lifted, int index)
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
                    ElementOfCollection(lifted.Constant.Type)
                ],
                value
            )
            : value;
    }

    private static Type ElementOfCollection(Type collection) =>
        // System.Type answers null for the element of what is no array.
        new NullFallback<Type>(
            collection.GetElementType(),
            () => collection.GetGenericArguments()[0]
        ).Value();

    private static bool SearchesValues(MethodCallExpression call) =>
        // C# 14 turns the Contains of an array into MemoryExtensions.Contains on a span.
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

    private static ConstantExpression SearchedValues(MethodCallExpression call) =>
        call switch
        {
            { Object: ConstantExpression list } => list,
            { Arguments: [MethodCallExpression { Arguments: [ConstantExpression spanned, ..] }, ..] } => spanned,
            { Arguments: [ConstantExpression values, ..] } => values,
            _ => throw new InvalidOperationException($"{call} searches no values of its own.")
        };

    private static Expression SoughtItem(MethodCallExpression call) => call.Arguments[^1];

    private static bool IsArray(Type collection) => collection.IsArray && collection.GetArrayRank() == 1;

    private static bool IsList(Type collection) =>
        collection.IsGenericType && collection.GetGenericTypeDefinition() == typeof(List<>);

    /// <summary>Value taken out of a condition, and whether the condition searches in it.</summary>
    private readonly record struct Lifted(ConstantExpression Constant, bool Searched);

    /// <summary>Visitor that writes the shape of a condition into the key and collects its values.</summary>
    // It refuses a node the key cannot describe.
    private sealed class ShapeNotingVisitor(
        StringBuilder key,
        List<Lifted> lifted,
        Dictionary<ParameterExpression, int> parameters,
        StrongBox<bool> refusal
    ) : ExpressionVisitor
    {
        public override Expression? Visit(Expression? node)
        {
            // An interpreted expression cannot hold a span.
            refusal.Value = refusal.Value || node is { } present && (!FitsKey(present) || present.Type.IsByRefLike);
            return refusal.Value ? node : base.Visit(node);
        }

        protected override Expression VisitLambda<TDelegate>(Expression<TDelegate> node)
        {
            key.Append("L(");
            AddClassToKey(node.Type);
            foreach (var parameter in node.Parameters)
            {
                parameters.TryAdd(
                    parameter,
                    parameters.Count
                );
                AddClassToKey(parameter.Type);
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
            // A constant without a value belongs to the shape.
            if (node.Value is { })
            {
                LiftOrRefuseRepeated(node, false);
                key.Append('C');
            }
            else
                key.Append('N');
            AddClassToKey(node.Type);
            return node;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            key.Append("M(");
            AddMemberToKey(node.Member);
            AddClassToKey(node.Type);
            if (node.Expression is { } holder)
                Visit(holder);
            key.Append(')');
            return node;
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            var searches = SearchesValues(node);
            key.Append(searches ? "S(" : "K(");
            AddMemberToKey(node.Method);
            foreach (var argument in node.Method.GetGenericArguments())
                AddClassToKey(argument);
            if (searches)
                LiftOrRefuseRepeated(
                    SearchedValues(node),
                    true
                );
            foreach (var part in
                searches
                    ? [
                        SoughtItem(node)
                    ]
                    : InstanceAndArguments(node)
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
            AddClassToKey(node.Type);
            if (node.Method is { } method)
                AddMemberToKey(method);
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
            AddClassToKey(node.Type);
            if (node.Method is { } method)
                AddMemberToKey(method);
            Visit(node.Left);
            Visit(node.Right);
            key.Append(')');
            return node;
        }

        protected override Expression VisitConditional(ConditionalExpression node)
        {
            key.Append("Q(");
            AddClassToKey(node.Type);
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
            AddClassToKey(node.TypeOperand);
            Visit(node.Expression);
            key.Append(')');
            return node;
        }

        private void LiftOrRefuseRepeated(ConstantExpression constant, bool searched)
        {
            // Both places of a repeated constant would share one variable.
            refusal.Value = refusal.Value || lifted.Any(each => each.Constant == constant);
            lifted.Add(
                constant.Value is { }
                    ? new Lifted(constant, searched)
                    : throw new ArgumentNullException($"{constant.Type}", "A condition searches in a collection that is missing.")
            );
        }

        private void AddClassToKey(Type kind) =>
            key.Append(kind.TypeHandle.Value)
                .Append(';');

        private void AddMemberToKey(MemberInfo member)
        {
            if (member.DeclaringType is { } holder)
                AddClassToKey(holder);
            key.Append(member.MetadataToken)
                .Append(';');
        }

        private static IEnumerable<Expression> InstanceAndArguments(MethodCallExpression call) =>
            (call.Object is { } instance ? [instance] : Array.Empty<Expression>()).Concat(call.Arguments);

        private static bool FitsKey(Expression node) =>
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

    /// <summary>Visitor that replaces each value by its expression, and each search by one in a hash set.</summary>
    private sealed class ConstantReplacingVisitor(IReadOnlyDictionary<ConstantExpression, Expression> replacements)
        : ExpressionVisitor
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

/// <summary>Shape of a condition: a function that prepares its values, and the test in use now.</summary>
public sealed record Shape<T>(Func<object[], object[]> ValuesAsReady, Func<Func<object[], T, bool>> Test);
