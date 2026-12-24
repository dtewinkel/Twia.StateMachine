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

    /// <summary>The snippet is a null-conditional expression, so there is only something to await when it is not null.</summary>
    NullConditionalAwaitable,

    /// <summary>The snippet already contains an await expression.</summary>
    ContainsAwait
}

public static class SnippetAnalyzer
{
    public static SnippetKind AnalyzeCondition(string? condition, SemanticModel semanticModel, int position)
        => Analyze(condition, semanticModel, position);

    /// <remarks>
    /// Just like the compiler does, see an assignment (including a discard) as a deliberate choice not to await.
    /// </remarks>
    public static SnippetKind AnalyzeAction(string? action, SemanticModel semanticModel, int position)
    {
        var kind = Analyze(action, semanticModel, position);

        return kind == SnippetKind.Awaitable && SyntaxFactory.ParseExpression(action!) is AssignmentExpressionSyntax
            ? SnippetKind.Sync
            : kind;
    }

    private static SnippetKind Analyze(string? snippet, SemanticModel semanticModel, int position)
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
        if (!IsAwaitable(expression, semanticModel, position))
        {
            return SnippetKind.Sync;
        }

        return IsNullConditional(expression) ? SnippetKind.NullConditionalAwaitable : SnippetKind.Awaitable;
    }

    /// <summary>
    /// Find the async calls in an action with multiple statements that are not awaited by the generated code.
    /// </summary>
    /// <returns>The code of the calls, or null when there are none.</returns>
    public static string? FindUnawaitedCalls(string? snippet, SnippetKind kind, SemanticModel semanticModel, int position)
    {
        if (string.IsNullOrWhiteSpace(snippet))
        {
            return null;
        }

        // Parse inside an async method, otherwise 'await' is not recognized as an operator.
        var root = SyntaxFactory.ParseCompilationUnit($"class C {{ async {CommonTypeNames.Void} M() {{ {snippet}; }} }}");
        var calls = root
            .DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .OfType<ExpressionStatementSyntax>()
            .Select(statement => statement.Expression);

        if (kind is SnippetKind.Awaitable or SnippetKind.NullConditionalAwaitable)
        {
            // The first statement is awaited by the generated code.
            calls = calls.Skip(1);
        }

        // An assignment is a deliberate choice not to await, see AnalyzeAction.
        var unawaited = calls
            .Where(call => call is not (AwaitExpressionSyntax or AssignmentExpressionSyntax))
            .Select(call => call.ToString())
            .Where(call => IsAwaitable(SyntaxFactory.ParseExpression(call), semanticModel, position))
            .ToList();

        return unawaited.Count == 0 ? null : string.Join("; ", unawaited);
    }

    /// <summary>
    /// Create the statement(s) for an action that must be awaited. Only the first statement is awaited.
    /// </summary>
    public static string ToAwaitedAction(string snippet, SnippetKind kind)
    {
        var expression = SyntaxFactory.ParseExpression(snippet);
        var remainder = snippet.Substring(expression.Span.End);

        return kind == SnippetKind.NullConditionalAwaitable
            // The extra block limits the scope of the variable, because a state can have more of these actions.
            ? $"{{ if ({expression} is {{ }} __awaitable) {{ await __awaitable; }} }}{remainder}"
            : $"{ToAwaited(expression)}{remainder};";
    }

    /// <summary>
    /// Create the boolean expression for a condition that must be awaited. A null-conditional condition is false when it is null.
    /// </summary>
    public static string ToAwaitedCondition(string snippet, SnippetKind kind)
        => kind == SnippetKind.NullConditionalAwaitable
            ? $"{snippet} switch {{ {{ }} __awaitable => await __awaitable, _ => false }}"
            : $"await ({snippet})";

    /// <summary>
    /// Create the awaited version of an expression, adding parentheses where the operator precedence of await requires it.
    /// </summary>
    private static string ToAwaited(ExpressionSyntax expression)
    {
        var simple = expression is InvocationExpressionSyntax
            or IdentifierNameSyntax
            or MemberAccessExpressionSyntax
            or ParenthesizedExpressionSyntax
            or ElementAccessExpressionSyntax;

        return simple ? $"await {expression}" : $"await ({expression})";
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

    private static bool IsNullConditional(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression is ConditionalAccessExpressionSyntax;
    }

    private static bool IsAwaitable(ExpressionSyntax expression, SemanticModel semanticModel, int position)
    {
        var bindable = (ExpressionSyntax)new NullConditionalRewriter(semanticModel, position).Visit(expression);
        var type = semanticModel.GetSpeculativeTypeInfo(position, bindable, SpeculativeBindingOption.BindAsExpression).Type;

        if (type is null or IErrorTypeSymbol || type.SpecialType != SpecialType.None)
        {
            return false;
        }

        // Same rule as the compiler: anything with a suitable GetAwaiter() method, including extension methods, can be awaited.
        return semanticModel
            .LookupSymbols(position, type, "GetAwaiter", includeReducedExtensionMethods: true)
            .OfType<IMethodSymbol>()
            .Any(method => method is { Parameters.Length: 0, ReturnsVoid: false }
                           && method.ReturnType.GetMembers("IsCompleted").OfType<IPropertySymbol>().Any()
                           && method.ReturnType.GetMembers("GetResult").OfType<IMethodSymbol>().Any());
    }

    /// <summary>
    /// Replace null-conditional access by regular member access. Roslyn can only determine the type of a null-conditional
    /// expression inside a method body, and a state method does not have one. Only use the result to determine a type.
    /// </summary>
    private sealed class NullConditionalRewriter(SemanticModel semanticModel, int position) : CSharpSyntaxRewriter
    {
        public override SyntaxNode VisitConditionalAccessExpression(ConditionalAccessExpressionSyntax node)
            => SyntaxFactory.ParseExpression(ToMemberAccess("", node));

        private string ToMemberAccess(string receiver, ExpressionSyntax expression)
        {
            if (expression is not ConditionalAccessExpressionSyntax conditional)
            {
                return $"{receiver}{Visit(expression)}";
            }

            var target = ToMemberAccess(receiver, conditional.Expression);
            var type = semanticModel.GetSpeculativeTypeInfo(position, SyntaxFactory.ParseExpression(target), SpeculativeBindingOption.BindAsExpression).Type;
            var isNullableValue = type is { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };

            return ToMemberAccess(isNullableValue ? $"{target}.Value" : target, conditional.WhenNotNull);
        }
    }
}
