using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>Reports a static class that holds no extension method.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StaticClassRule : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor DESCRIPTOR = new(
        "APIA1001",
        "A static class holds extension methods",
        "'{0}' is a static class without extension methods. A static class only holds extension methods: move its behaviour into a class that implements an interface.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(DESCRIPTOR);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind == TypeKind.Class && type.IsStatic && !HoldsExtensions(type))
            context.ReportDiagnostic(
                Diagnostic.Create(DESCRIPTOR, type.Locations[0], type.Name)
            );
    }

    private static bool HoldsExtensions(INamedTypeSymbol type) =>
        type.GetMembers()
            .OfType<IMethodSymbol>()
            .Any(method => method.IsExtensionMethod);
}
