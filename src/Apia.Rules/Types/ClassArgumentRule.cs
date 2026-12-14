using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Apia.Rules.Types;

/// <summary>
/// Fails the build where a class the code declares is written as the type argument of a generic type or method; an
/// interface, a record, a struct and the types of other assemblies pass.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClassArgumentRule : DiagnosticAnalyzer
{
    private readonly DiagnosticDescriptor descriptor = new(
        "APIA1019",
        "A type argument is an interface or a record",
        "'{0}' is a class and stands here as a type argument. A type argument is an interface or a record: name the interface '{0}' implements.",
        "Types",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.TypeArgumentList);
    }

    private void Analyze(SyntaxNodeAnalysisContext context)
    {
        foreach (var argument in ((TypeArgumentListSyntax)context.Node).Arguments)
            if (context.SemanticModel.GetTypeInfo(argument).Type is INamedTypeSymbol { TypeKind: TypeKind.Class, IsRecord: false } named &&
                IsOfTheCode(named, context.SemanticModel.Compilation)
            )
                context.ReportDiagnostic(
                    Diagnostic.Create(descriptor, argument.GetLocation(), named.Name)
                );
    }

    /// <summary>
    /// Whether the class stands in the code of this repository: in the compilation itself, or in an assembly it
    /// references from neither a package nor the SDK.
    /// </summary>
    private static bool IsOfTheCode(INamedTypeSymbol type, Compilation compilation) =>
        SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly) ||
        compilation.GetMetadataReference(type.ContainingAssembly) is PortableExecutableReference { FilePath: { } path } &&
        !IsDelivered(path.Replace('\\', '/'));

    /// <summary>Whether the assembly at the path came as a package or with the SDK.</summary>
    private static bool IsDelivered(string path) =>
        path.Contains("/.nuget/") || path.Contains("/packs/") || path.Contains("/shared/");
}
