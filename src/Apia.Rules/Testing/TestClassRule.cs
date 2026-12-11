using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Apia.Rules.Types;

namespace Apia.Rules.Testing;

/// <summary>
/// Reports a member of a test class that is no test. A private static helper, a private type nested in the class and a
/// private constant stand beside the tests.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TestClassRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA5001",
        "A test class holds only tests",
        "'{0}.{1}' is no test. A test class holds tests only: a helper stands beside them as a private static method, a type only this class uses as a private nested type, and whatever a test needs to arrange belongs in the test, or in an object of its own.",
        "Testing",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind == TypeKind.Class && type.HoldsTests())
            foreach (var member in type.GetMembers()
                .Where(IsNoTestNorHelper)
            )
                context.ReportDiagnostic(
                    Diagnostic.Create(descriptor, member.Locations[0], type.Name, member.Name)
                );
    }

    /// <summary>Whether the member an author wrote is neither a test nor what stands beside the tests.</summary>
    private static bool IsNoTestNorHelper(ISymbol member) =>
        !member.IsImplicitlyDeclared &&
        !member.IsTest() &&
        member switch
        {
            IMethodSymbol method => method.MethodKind is MethodKind.Constructor or MethodKind.StaticConstructor ||
                                    method.MethodKind == MethodKind.Ordinary && !(method.IsStatic && method.DeclaredAccessibility == Accessibility.Private),
            INamedTypeSymbol nested => nested.DeclaredAccessibility != Accessibility.Private,
            IFieldSymbol field => !(field.IsConst && field.DeclaredAccessibility == Accessibility.Private),
            IPropertySymbol or IEventSymbol => true,
            _ => false
        };
}
