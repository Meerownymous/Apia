using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Apia.Rules.Types;

namespace Apia.Rules.Names;

/// <summary>Reports a name of more than four words that its declaration chose; a test passes.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ShortNameRule : DiagnosticAnalyzer
{
    private const int MAX_WORDS = 4;

    private readonly DiagnosticDescriptor descriptor = new(
        "APIA4009",
        "A name holds four words at most",
        "The {1} '{0}' holds {2} words. A name holds four words at most: the folder and the signature carry the rest, as PostgresFeedWarp leaves the member to the Terms of its query.",
        "Names",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true
    );

    // A run of capitals is one word, and digits join the word before them: SQLServer, Utf8Json.
    private readonly Regex word = new(@"\p{Lu}+(?!\p{Ll})\d*|\p{Lu}?\p{Ll}+\d*|\d+");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(
            Analyze,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.EnumDeclaration,
            SyntaxKind.EnumMemberDeclaration,
            SyntaxKind.DelegateDeclaration,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.LocalFunctionStatement,
            SyntaxKind.PropertyDeclaration,
            SyntaxKind.EventDeclaration,
            SyntaxKind.VariableDeclarator,
            SyntaxKind.SingleVariableDesignation,
            SyntaxKind.ForEachStatement,
            SyntaxKind.Parameter,
            SyntaxKind.TypeParameter
        );
    }

    private void Analyze(SyntaxNodeAnalysisContext context)
    {
        var name = Name(context.Node);
        var symbol = context.SemanticModel.GetDeclaredSymbol(context.Node, context.CancellationToken);
        var words = symbol is null ? 0 : word.Matches(Counted(symbol, name.ValueText)).Count;
        if (words > MAX_WORDS && IsChosen(symbol!, name))
            context.ReportDiagnostic(
                Diagnostic.Create(descriptor, name.GetLocation(), name.ValueText, Kind(symbol!), words)
            );
    }

    /// <summary>The name that the declaration gives.</summary>
    private static SyntaxToken Name(SyntaxNode declaration) =>
        declaration switch
        {
            BaseTypeDeclarationSyntax syntax => syntax.Identifier,
            EnumMemberDeclarationSyntax syntax => syntax.Identifier,
            DelegateDeclarationSyntax syntax => syntax.Identifier,
            MethodDeclarationSyntax syntax => syntax.Identifier,
            LocalFunctionStatementSyntax syntax => syntax.Identifier,
            PropertyDeclarationSyntax syntax => syntax.Identifier,
            EventDeclarationSyntax syntax => syntax.Identifier,
            VariableDeclaratorSyntax syntax => syntax.Identifier,
            SingleVariableDesignationSyntax syntax => syntax.Identifier,
            ForEachStatementSyntax syntax => syntax.Identifier,
            ParameterSyntax syntax => syntax.Identifier,
            TypeParameterSyntax syntax => syntax.Identifier,
            _ => default
        };

    /// <summary>
    /// The part of the name whose words count: the leading I of an interface and the Tests of a test class left out.
    /// </summary>
    private static string Counted(ISymbol symbol, string name) =>
        symbol switch
        {
            INamedTypeSymbol { TypeKind: TypeKind.Interface } when name.Length > 1
                                                                   && name[0] == 'I'
                                                                   && char.IsUpper(name[1]) =>
                name.Substring(1),
            INamedTypeSymbol { TypeKind: TypeKind.Class } when name.EndsWith("Tests") =>
                name.Substring(0, name.Length - "Tests".Length),
            _ => name
        };

    /// <summary>Whether this declaration chose the name, which a test, an override and a further partial part did not.</summary>
    private static bool IsChosen(ISymbol symbol, SyntaxToken name) =>
        !symbol.IsTest()
        && !IsImposed(symbol)
        && symbol.Locations.FirstOrDefault() is { } first
        && first.SourceTree == name.SyntaxTree
        && first.SourceSpan == name.Span;

    /// <summary>Whether a base class or an interface gives the name.</summary>
    private static bool IsImposed(ISymbol symbol) =>
        symbol is IParameterSymbol parameter
            ? Originals(parameter.ContainingSymbol)
                .Select(Parameters)
                .Any(parameters =>
                    parameters.Length > parameter.Ordinal
                    && parameters[parameter.Ordinal].Name == parameter.Name
                )
            : Originals(symbol).Any();

    /// <summary>The members of a base class and of the interfaces that the member overrides or implements.</summary>
    private static IEnumerable<ISymbol> Originals(ISymbol member) =>
        Overridden(member)
            .Concat(
                member.ContainingType is { } type
                    ? type.AllInterfaces
                        .SelectMany(contract => contract.GetMembers(member.Name))
                        .Where(declared =>
                            SymbolEqualityComparer.Default.Equals(
                                type.FindImplementationForInterfaceMember(declared),
                                member
                            )
                        )
                    : Enumerable.Empty<ISymbol>()
            );

    /// <summary>The member of a base class that the member overrides, and the interface members it spells out.</summary>
    private static IEnumerable<ISymbol> Overridden(ISymbol member) =>
        member switch
        {
            IMethodSymbol method => method.ExplicitInterfaceImplementations
                .Cast<ISymbol>()
                .Concat(new ISymbol?[] { method.OverriddenMethod }.OfType<ISymbol>()),
            IPropertySymbol property => property.ExplicitInterfaceImplementations
                .Cast<ISymbol>()
                .Concat(new ISymbol?[] { property.OverriddenProperty }.OfType<ISymbol>()),
            IEventSymbol happening => happening.ExplicitInterfaceImplementations
                .Cast<ISymbol>()
                .Concat(new ISymbol?[] { happening.OverriddenEvent }.OfType<ISymbol>()),
            _ => Enumerable.Empty<ISymbol>()
        };

    /// <summary>The parameters of a method or an indexer.</summary>
    private static ImmutableArray<IParameterSymbol> Parameters(ISymbol member) =>
        member switch
        {
            IMethodSymbol method => method.Parameters,
            IPropertySymbol property => property.Parameters,
            _ => ImmutableArray<IParameterSymbol>.Empty
        };

    /// <summary>The kind of declaration, as a reader calls it.</summary>
    private static string Kind(ISymbol symbol) =>
        symbol switch
        {
            INamedTypeSymbol { IsRecord: true } => "record",
            INamedTypeSymbol type => type.TypeKind.ToString().ToLowerInvariant(),
            IMethodSymbol { MethodKind: MethodKind.LocalFunction } => "local function",
            IMethodSymbol => "method",
            IPropertySymbol => "property",
            IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } => "enum member",
            IFieldSymbol { IsConst: true } => "constant",
            IFieldSymbol => "field",
            IEventSymbol => "event",
            IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } } =>
                "lambda parameter",
            IParameterSymbol => "parameter",
            ILocalSymbol { IsConst: true } => "constant",
            ILocalSymbol => "local",
            ITypeParameterSymbol => "type parameter",
            _ => "name"
        };
}
