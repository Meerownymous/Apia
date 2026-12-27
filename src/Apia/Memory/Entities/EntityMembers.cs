using System.Linq.Expressions;
using System.Reflection;
using Apia.Memory.Store;

namespace Apia.Memory.Entities;

/// <summary>Members of the entity that an expression names: <c>post.PostId</c>, or several in an anonymous object.</summary>
// Empty if one of them is computed or belongs to another object.
public sealed class EntityMembers(Expression expression)
    : ReadOnlyCollectionEnvelope<MemberInfo>(() => Named(expression))
{
    // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
    private static IReadOnlyCollection<MemberInfo> Named(Expression named) =>
        named switch
        {
            MemberExpression { Expression: ParameterExpression } member => [member.Member],
            // C# adds a conversion where the expression has to give an object. One to a value may compute it.
            UnaryExpression { NodeType: ExpressionType.Convert, Type.IsValueType: false, Operand: not UnaryExpression } conversion =>
                Named(conversion.Operand),
            NewExpression { Members.Count: > 0 } anonymous when anonymous.Arguments.All(NamesOwnMember) =>
                anonymous.Arguments.SelectMany(Named)
                    .ToList(),
            _ => []
        };

    private static bool NamesOwnMember(Expression part) => part is MemberExpression { Expression: ParameterExpression };
#pragma warning restore STRICT1022
}
