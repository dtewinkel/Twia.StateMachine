using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Twia.StateMachine.CodeGenerator.Declarations;

/// <summary>
/// How an action or condition snippet behaves with respect to async code.
/// </summary>
public enum SnippetKind
{
    /// <summary>Regular synchronous code (or code that could not be analyzed).</summary>
    Sync = 0,

    /// <summary>The snippet evaluates to an awaitable (e.g. a Task) and must be awaited by the generated code.</summary>
    Awaitable,

    /// <summary>The snippet already contains an await expression.</summary>
    ContainsAwait
}

public static class SnippetAnalyzer
{
    public static SnippetKind Analyze(string? snippet, SemanticModel semanticModel, int position)
    {
        if (string.IsNullOrWhiteSpace(snippet))
        {
            return SnippetKind.Sync;
        }

        if (ContainsAwait(snippet!))
        {
            return SnippetKind.ContainsAwait;
        }

        var expression = SyntaxFactory.ParseExpression(snippet!);
        var type = semanticModel.GetSpeculativeTypeInfo(position, expression, SpeculativeBindingOption.BindAsExpression).Type;

        return IsAwaitable(type) ? SnippetKind.Awaitable : SnippetKind.Sync;
    }

    /// <summary>
    /// Create the awaited version of a snippet, adding parentheses where the operator precedence of await requires it.
    /// </summary>
    public static string ToAwaited(string snippet)
    {
        var expression = SyntaxFactory.ParseExpression(snippet);
        var simple = expression is InvocationExpressionSyntax
            or IdentifierNameSyntax
            or MemberAccessExpressionSyntax
            or ParenthesizedExpressionSyntax
            or ElementAccessExpressionSyntax
            or ConditionalAccessExpressionSyntax;

        return simple ? $"await {snippet}" : $"await ({snippet})";
    }

    private static bool ContainsAwait(string snippet)
    {
        // Parse inside an async method, otherwise 'await' is not recognized as an operator.
        var root = SyntaxFactory.ParseCompilationUnit($"class C {{ async {CommonTypeNames.Void} M() {{ _ = ({snippet}); }} }}");

        return root
            .DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .OfType<AwaitExpressionSyntax>()
            .Any();
    }

    private static bool IsAwaitable(ITypeSymbol? type)
    {
        if (type is null or IErrorTypeSymbol)
        {
            return false;
        }

        return type.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) is
            CommonTypeNames.Task
            or CommonTypeNames.Task + "<TResult>"
            or CommonTypeNames.ValueTaskPrefix
            or CommonTypeNames.ValueTaskPrefix + "<TResult>";
    }
}
