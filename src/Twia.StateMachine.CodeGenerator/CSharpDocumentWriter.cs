using System.CodeDom.Compiler;
using System.Globalization;
using System.Text;
using Twia.StateMachine.CodeGenerator.Declarations;

namespace Twia.StateMachine.CodeGenerator;

public class CSharpDocumentWriter(int capacity = 10000)
    : IndentedTextWriter(new StringWriter(new StringBuilder(capacity), CultureInfo.InvariantCulture))
{
    /// <summary>
    /// When true, snippets that are awaitable are awaited in the generated code.
    /// </summary>
    public bool AsyncSnippets { get; init; }

    private string ToConditionText(TransitionDeclaration transition)
        => AsyncSnippets && transition.ConditionKind is SnippetKind.Awaitable or SnippetKind.NullConditionalAwaitable
            ? SnippetAnalyzer.ToAwaitedCondition(transition.Condition!, transition.ConditionKind)
            : transition.Condition!;

    private string ToActionText(TransitionDeclaration transition)
        => AsyncSnippets && transition.ActionKind is SnippetKind.Awaitable or SnippetKind.NullConditionalAwaitable
            ? SnippetAnalyzer.ToAwaitedAction(transition.Action!, transition.ActionKind)
            : $"{transition.Action};";

    public void WriteLineBlockOpen()
    {
        WriteLine("{");
        Indent++;
    }

    public void WriteLineBlockClose()
    {
        Indent--;
        WriteLine("}");
    }

    public void WriteLineNoTabs()
    {
        WriteLineNoTabs("");
    }

    public bool WriteSeparatorLine(bool first)
    {
        if (!first)
        {
            WriteLineNoTabs();
        }
        return false;
    }

    public void AddEnumMembers(List<string> members, bool moreToFollow = false, int? firstValue = null, string? summaryTemplate = null)
    {
        var count = members.Count;
        var position = 1;
        foreach (var member in members)
        {
            if (summaryTemplate is not null)
            {
                WriteLine($"/// <summary>{string.Format(summaryTemplate, member)}</summary>");
            }
            Write($"{member}");
            if (firstValue.HasValue && position == 1)
            {
                Write($" = {firstValue.Value}");
            }
            WriteLine(position == count && !moreToFollow ? "" : ",");
            position++;
        }
    }

    public void WriteConditionActionAndTransition(TransitionDeclaration transitionDeclaration, string? onExitCall, Action<CSharpDocumentWriter, TransitionDeclaration> addBody)
    {
        var condition = transitionDeclaration.Condition;
        var hasCondition = !string.IsNullOrWhiteSpace(condition);
        var action = transitionDeclaration.Action;
        var hasAction = !string.IsNullOrWhiteSpace(action);

        if (hasCondition)
        {
            WriteMappedLine($"if ({ToConditionText(transitionDeclaration)})", transitionDeclaration.ConditionSource);
            WriteLineBlockOpen();
        }

        if (!string.IsNullOrWhiteSpace(onExitCall))
        {
            WriteLine(onExitCall);
        }

        if (hasAction)
        {
            WriteMappedLine(ToActionText(transitionDeclaration), transitionDeclaration.ActionSource);
            WriteLineNoTabs();
        }

        addBody(this, transitionDeclaration);

        if (hasCondition)
        {
            WriteLineBlockClose();
        }
    }

    public void WriteConditionAndAction(TransitionDeclaration transitionDeclaration)
    {
        var condition = transitionDeclaration.Condition;
        var hasCondition = !string.IsNullOrWhiteSpace(condition);

        if (hasCondition)
        {
            WriteMappedLine($"if ({ToConditionText(transitionDeclaration)})", transitionDeclaration.ConditionSource);
            WriteLineBlockOpen();
        }
        WriteMappedLine(ToActionText(transitionDeclaration), transitionDeclaration.ActionSource);
        if (hasCondition)
        {
            WriteLineBlockClose();
        }
    }

    private void WriteMappedLine(string text, SnippetSourceLocation? source)
    {
        if (source is not null)
        {
            // Unlike C# string literals, #line filenames preserve backslashes literally.
            WriteLineNoTabs($"#line {source.Line.ToString(CultureInfo.InvariantCulture)} \"{source.Path}\"");
        }

        WriteLine(text);

        if (source is not null)
        {
            WriteLineNoTabs("#line default");
        }
    }
}