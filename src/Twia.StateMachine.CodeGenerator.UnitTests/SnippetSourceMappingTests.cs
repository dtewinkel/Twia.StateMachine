using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Twia.StateMachine;

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[TestClass]
public sealed class SnippetSourceMappingTests
{
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);
    private static readonly MetadataReference[] References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
        .Append(typeof(StateMachineAttribute).Assembly.Location)
        .Distinct()
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    [TestMethod]
    [DataRow("OnEntry(\"MissingAction()\", Condition = \"MissingCondition\")")]
    [DataRow("OnExit(action: \"MissingAction()\", Condition = \"MissingCondition\")")]
    [DataRow("Transition(nameof(Fire), nameof(Ready), Action = \"MissingAction()\", Condition = \"MissingCondition\")")]
    [DataRow("TransitionAfter(\"00:00:01\", nameof(Ready), Action = \"MissingAction()\", Condition = \"MissingCondition\")")]
    [DataRow("TriggerlessTransition(nameof(Ready), Action = \"MissingAction()\", Condition = \"MissingCondition\")")]
    [DataRow("InternalTransition(action: \"MissingAction()\", trigger: nameof(Fire), Condition = \"MissingCondition\")")]
    [DataRow("InternalAfter(\"00:00:01\", \"MissingAction()\", Condition = \"MissingCondition\")")]
    [DataRow("InternalAfterEvery(\"00:00:01\", \"MissingAction()\", Condition = \"MissingCondition\")")]
    public void CompilerErrors_MapToAttributeArguments(string attribute)
    {
        var source = CreateSource(attribute);
        var path = "C:\\source\\Machine.cs";
        var (output, generated, generatorDiagnostics) = Generate(source, path);

        Assert.IsEmpty(generatorDiagnostics);
        var errors = output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.HasCount(2, errors);
        Assert.IsTrue(errors.All(d => d.Id == "CS0103"));
        var expectedLine = source[..source.IndexOf("[" + attribute, StringComparison.Ordinal)].Count(c => c == '\n');
        foreach (var error in errors)
        {
            var span = error.Location.GetMappedLineSpan();
            Assert.AreEqual(path, span.Path);
            Assert.AreEqual(expectedLine, span.StartLinePosition.Line);
        }

        Assert.AreEqual(2, generated.Split("#line default", StringSplitOptions.None).Length - 1);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void GeneratedControlFlow_AlwaysUsesBraces(bool isAsync)
    {
        var source = CreateSource("InternalAfterEvery(\"00:00:01\", \"Run()\", Condition = \"Enabled\")");
        if (isAsync)
        {
            source = source.Replace("[StateMachine]", "[AsyncStateMachine]", StringComparison.Ordinal)
                .Replace("partial void", "partial global::System.Threading.Tasks.Task", StringComparison.Ordinal);
        }
        var (output, generated, diagnostics) = Generate(source, "Machine.cs");

        diagnostics.Should().BeEmpty();
        output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var bodies = CSharpSyntaxTree.ParseText(generated, ParseOptions).GetRoot().DescendantNodes()
            .Select(node => node switch
            {
                IfStatementSyntax statement => statement.Statement,
                ElseClauseSyntax clause when clause.Statement is not IfStatementSyntax => clause.Statement,
                ForStatementSyntax statement => statement.Statement,
                CommonForEachStatementSyntax statement => statement.Statement,
                WhileStatementSyntax statement => statement.Statement,
                DoStatementSyntax statement => statement.Statement,
                LockStatementSyntax statement => statement.Statement,
                UsingStatementSyntax statement => statement.Statement,
                FixedStatementSyntax statement => statement.Statement,
                _ => (StatementSyntax?)null
            })
            .Where(body => body is not null).ToArray();
        bodies.Should().NotBeEmpty().And.AllBeOfType<BlockSyntax>();
    }

    [TestMethod]
    public void ValidSnippets_KeepAccessToPrivateClassContext()
    {
        var source = CreateSource("OnEntry(\"Run()\", Condition = \"Enabled\")");
        var (output, _, generatorDiagnostics) = Generate(source, "Machine.cs");

        Assert.IsEmpty(generatorDiagnostics);
        Assert.IsEmpty(output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray());
    }

    [TestMethod]
    public void MultilineAttribute_MapsEachArgumentSeparately()
    {
        var source = CreateSource("OnEntry(\n        action: \"MissingAction();\\nMissingSecondAction()\",\n        Condition = \"42\")");
        var (output, _, generatorDiagnostics) = Generate(source, "Machine.cs");

        Assert.IsEmpty(generatorDiagnostics);
        var errors = output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.HasCount(3, errors);
        var actionLine = source[..source.IndexOf("action:", StringComparison.Ordinal)].Count(c => c == '\n');
        var conditionLine = source[..source.IndexOf("Condition =", StringComparison.Ordinal)].Count(c => c == '\n');
        var conditionError = errors.Single(d => d.Id == "CS0029");
        Assert.AreEqual(conditionLine, conditionError.Location.GetMappedLineSpan().StartLinePosition.Line);
        var actionErrors = errors.Where(d => d.Id == "CS0103")
            .OrderBy(d => d.Location.GetMappedLineSpan().StartLinePosition.Line).ToArray();
        Assert.HasCount(2, actionErrors);
        Assert.AreEqual(actionLine, actionErrors[0].Location.GetMappedLineSpan().StartLinePosition.Line);
        Assert.AreEqual(actionLine + 1, actionErrors[1].Location.GetMappedLineSpan().StartLinePosition.Line);
        Assert.IsTrue(errors.All(d => d.Location.GetMappedLineSpan().Path == "Machine.cs"));
    }

    [TestMethod]
    public void Mapping_RespectsExistingSourceDirectivesAndRestoresGeneratedLocation()
    {
        var source = CreateSource("OnEntry(\"MissingAction()\", Condition = \"MissingCondition\")")
            .Replace("    [OnEntry", "#line 100 \"Original.cs\"\n    [OnEntry", StringComparison.Ordinal)
            .Replace("    private partial void Ready();", "#line default\n    private partial void Ready();", StringComparison.Ordinal);
        var (output, generated, _) = Generate(source, "Machine.cs");

        foreach (var error in output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
        {
            var span = error.Location.GetMappedLineSpan();
            Assert.AreEqual("Original.cs", span.Path);
            Assert.AreEqual(99, span.StartLinePosition.Line);
        }

        var generatedTree = output.SyntaxTrees.Single(t => t.GetText().ToString() == generated);
        var generatedMethod = generatedTree.GetRoot().DescendantNodes()
            .OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax>()
            .Single(m => m.Identifier.ValueText == "Ready");
        var closeBraceLocation = generatedMethod.Body!.CloseBraceToken.GetLocation();
        Assert.AreEqual(closeBraceLocation.GetLineSpan(), closeBraceLocation.GetMappedLineSpan());
    }

    [TestMethod]
    public void Mapping_PreservesWindowsPathsWithSpaces()
    {
        var path = "C:\\source folder\\Machine.cs";
        var (output, _, generatorDiagnostics) = Generate(CreateSource("OnEntry(\"MissingAction()\")"), path);

        Assert.IsEmpty(generatorDiagnostics);
        var error = output.GetDiagnostics().Single(d => d.Severity == DiagnosticSeverity.Error);
        Assert.AreEqual("CS0103", error.Id);
        Assert.AreEqual(path, error.Location.GetMappedLineSpan().Path);
    }

    [TestMethod]
    public void AwaitSnippetInSyncMachine_ReportsAsyncStateMachineRequirement()
    {
        var source = CreateSource("OnEntry(\"await global::System.Threading.Tasks.Task.Yield()\")");
        var (_, _, generatorDiagnostics) = Generate(source, "Machine.cs");

        var diagnostic = generatorDiagnostics.Single(d => d.Id == "SMG0016");
        Assert.AreEqual(DiagnosticSeverity.Error, diagnostic.Severity);
    }

    [TestMethod]
    [DataRow("public", Accessibility.Public)]
    [DataRow("internal", Accessibility.Internal)]
    [DataRow("protected", Accessibility.Protected)]
    [DataRow("protected internal", Accessibility.ProtectedOrInternal)]
    [DataRow("private protected", Accessibility.ProtectedAndInternal)]
    [DataRow("private", Accessibility.Private)]
    public void PostMethod_HasSameAccessibilityAsTrigger(string modifiers, Accessibility expected)
    {
        var source = $$"""
            using System.Threading.Tasks;
            using Twia.StateMachine;

            [AsyncStateMachine]
            public partial class Machine
            {
                [Trigger]
                {{modifiers}} partial Task Go();

                [InitialState]
                private partial Task Ready();
            }
            """;
        var (output, _, diagnostics) = Generate(source, "Machine.cs");

        diagnostics.Should().BeEmpty();
        output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var machine = output.GetTypeByMetadataName("Machine")!;
        machine.GetMembers("Go").Single().DeclaredAccessibility.Should().Be(expected);
        machine.GetMembers("PostGo").Single().DeclaredAccessibility.Should().Be(expected);
    }

    [TestMethod]
    [DataRow("SaveAsync()", "await SaveAsync();")]
    [DataRow("SaveAsync();", "await SaveAsync();;")]
    [DataRow("SaveAsync().ConfigureAwait(false)", "await SaveAsync().ConfigureAwait(false);")]
    [DataRow("SaveValueAsync().ConfigureAwait(false)", "await SaveValueAsync().ConfigureAwait(false);")]
    [DataRow("global::System.Threading.Tasks.Task.Yield()", "await global::System.Threading.Tasks.Task.Yield();")]
    [DataRow("Other?.SaveAsync()", "{ if (Other?.SaveAsync() is { } __awaitable) { await __awaitable; } }")]
    [DataRow("Other?.SaveAsync();", "{ if (Other?.SaveAsync() is { } __awaitable) { await __awaitable; } };")]
    [DataRow("Other?.SaveValueAsync()", "{ if (Other?.SaveValueAsync() is { } __awaitable) { await __awaitable; } }")]
    [DataRow("Other?.Other?.SaveAsync().ConfigureAwait(false)", "{ if (Other?.Other?.SaveAsync().ConfigureAwait(false) is { } __awaitable) { await __awaitable; } }")]
    [DataRow("Value?.SaveAsync()", "{ if (Value?.SaveAsync() is { } __awaitable) { await __awaitable; } }")]
    [DataRow("Other?.Value?.SaveAsync()", "{ if (Other?.Value?.SaveAsync() is { } __awaitable) { await __awaitable; } }")]
    [DataRow("_ = SaveAsync()", "_ = SaveAsync();")]
    [DataRow("_ = Other?.SaveAsync()", "_ = Other?.SaveAsync();")]
    [DataRow("Pending = SaveAsync()", "Pending = SaveAsync();")]
    [DataRow("Pending ??= SaveAsync()", "Pending ??= SaveAsync();")]
    [DataRow("_ = await LoadAsync()", "_ = await LoadAsync();")]
    [DataRow("Other?.Log()", "Other?.Log();")]
    [DataRow("Log()", "Log();")]
    public void AsyncAction_IsAwaited(string action, string expected)
    {
        var (output, generated, diagnostics) = Generate(CreateAsyncSource(action), "Machine.cs");

        diagnostics.Should().BeEmpty();
        output.GetDiagnostics().Where(d => d.Severity >= DiagnosticSeverity.Warning).Should().BeEmpty();
        generated.Split('\n').Select(line => line.Trim()).Should().Contain(expected);
    }

    [TestMethod]
    [DataRow("Log(); SaveAsync()", "SaveAsync()")]
    [DataRow("Log(); Other?.SaveAsync();", "Other?.SaveAsync()")]
    [DataRow("SaveAsync(); SaveValueAsync()", "SaveValueAsync()")]
    [DataRow("_ = SaveAsync(); SaveValueAsync()", "SaveValueAsync()")]
    [DataRow("SaveAsync(); await SaveAsync()", "SaveAsync()")]
    [DataRow("if (Allowed) { SaveAsync(); }", "SaveAsync()")]
    public void UnawaitedCallInActionWithMultipleStatements_ReportsWarning(string action, string call)
    {
        var (output, _, diagnostics) = Generate(CreateAsyncSource(action), "Machine.cs");

        var diagnostic = diagnostics.Should().ContainSingle().Subject;
        diagnostic.Id.Should().Be("SMG0017");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage().Should().Contain($"does not await '{call}'");
        output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
    }

    [TestMethod]
    [DataRow("Log(); await SaveAsync()")]
    [DataRow("Log(); _ = SaveAsync()")]
    [DataRow("Log(); Log()")]
    [DataRow("SaveAsync(); Log()")]
    [DataRow("Log(); Run(async () => { await SaveAsync(); })")]
    public void ActionWithMultipleStatements_WithoutForgottenAwait_HasNoWarning(string action)
    {
        var (output, _, diagnostics) = Generate(CreateAsyncSource(action), "Machine.cs");

        diagnostics.Should().BeEmpty();
        output.GetDiagnostics().Where(d => d.Severity >= DiagnosticSeverity.Warning).Should().BeEmpty();
    }

    [TestMethod]
    [DataRow("_ = global::System.Threading.Tasks.Task.Delay(1)")]
    [DataRow("Pending = global::System.Threading.Tasks.Task.Delay(1)")]
    public void AssignedTaskInSyncMachine_IsAllowed(string action)
    {
        var source = CreateSource($"OnEntry(\"{action}\")")
            .Replace("private void Run() { }", "private global::System.Threading.Tasks.Task? Pending { get; set; }", StringComparison.Ordinal);
        var (output, generated, diagnostics) = Generate(source, "Machine.cs");

        diagnostics.Should().BeEmpty();
        output.GetDiagnostics().Where(d => d.Severity >= DiagnosticSeverity.Warning).Should().BeEmpty();
        generated.Should().Contain($" {action};");
    }

    [TestMethod]
    public void Mapping_UpdatesWhenAttributeMoves()
    {
        var source = CreateSource("OnEntry(\"MissingAction()\")");
        var originalTree = CSharpSyntaxTree.ParseText(source, ParseOptions, "Machine.cs");
        var compilation = CreateCompilation(originalTree);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new StateMachineIncrementalCodeGenerator().AsSourceGenerator()], parseOptions: ParseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _);

        var movedTree = CSharpSyntaxTree.ParseText("\n\n" + source, ParseOptions, "Machine.cs");
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation.ReplaceSyntaxTree(originalTree, movedTree), out var output, out var diagnostics);

        Assert.IsEmpty(diagnostics);
        var error = output.GetDiagnostics().Single(d => d.Severity == DiagnosticSeverity.Error);
        var expectedLine = source[..source.IndexOf("[OnEntry", StringComparison.Ordinal)].Count(c => c == '\n') + 2;
        Assert.AreEqual(expectedLine, error.Location.GetMappedLineSpan().StartLinePosition.Line);
    }

    private static string CreateSource(string attribute) => $$"""
        using Twia.StateMachine;
        [StateMachine]
        public partial class Machine
        {
            private bool Enabled => true;
            private void Run() { }
            [InitialState]
            [{{attribute}}]
            private partial void Ready();
            [Trigger]
            public partial void Fire();
        }
        """;

    private static string CreateAsyncSource(string action) => $$"""
        using System;
        using System.Threading.Tasks;
        using Twia.StateMachine;

        [Twia.StateMachine.AsyncStateMachine]
        public partial class Machine
        {
            public struct Store { public Task SaveAsync() => Task.CompletedTask; }
            public Machine? Other { get; set; }
            public Store? Value { get; set; }
            private bool Allowed => true;
            private void Log() { }
            private void Run(Func<Task> work) { }
            private Task? Pending { get; set; }
            private Task<int> LoadAsync() => Task.FromResult(1);
            private Task SaveAsync() => Task.CompletedTask;
            private ValueTask SaveValueAsync() => default;

            [InitialState]
            [OnEntry("{{action}}")]
            private partial Task Ready();
        }
        """;

    private static CSharpCompilation CreateCompilation(SyntaxTree tree) => CSharpCompilation.Create(
        "SnippetMappings", [tree], References,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

    private static (Compilation Output, string Generated, IReadOnlyList<Diagnostic> Diagnostics) Generate(string source, string path)
    {
        var tree = CSharpSyntaxTree.ParseText(source, ParseOptions, path);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new StateMachineIncrementalCodeGenerator().AsSourceGenerator()], parseOptions: ParseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(CreateCompilation(tree), out var output, out var diagnostics);
        var generated = driver.GetRunResult().Results.Single().GeneratedSources.Single().SourceText.ToString();
        return (output, generated, diagnostics);
    }
}
