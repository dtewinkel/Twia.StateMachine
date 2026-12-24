using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Twia.StateMachine.IntegrationTests;

[AsyncStateMachine]
public partial class AsyncSnippetMachine
{
    public class Worker
    {
        public TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task WorkAsync() => Release.Task;

        public ValueTask WorkValueAsync() => new(Release.Task);

        public Task<bool> IsAllowedAsync() => Release.Task;
    }

    public Worker? Optional { get; set; }

    public Worker Required { get; } = new();

    public int Count { get; private set; }

    [Trigger]
    public partial Task Configured();

    [Trigger]
    public partial Task NullConditional();

    [Trigger]
    public partial Task NullConditionalValue();

    [Trigger]
    public partial Task Guarded();

    [Trigger]
    public partial Task Noop();

    [InitialState]
    [InternalTransition(nameof(Configured), "Required.WorkAsync().ConfigureAwait(false)")]
    [InternalTransition(nameof(NullConditional), "Optional?.WorkAsync()")]
    [InternalTransition(nameof(NullConditionalValue), "Optional?.WorkValueAsync().ConfigureAwait(false)")]
    [InternalTransition(nameof(Guarded), "Count++", Condition = "Optional?.IsAllowedAsync()")]
    [InternalTransition(nameof(Guarded), "Optional?.WorkAsync()", Condition = "Optional?.IsAllowedAsync()")]
    private partial Task Ready();
}

[TestClass]
public class AsyncSnippetTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static async Task<AsyncSnippetMachine> CreateAsync(AsyncSnippetMachine.Worker? optional)
    {
        var machine = new AsyncSnippetMachine { Optional = optional };
        await machine.InitializeStateMachineAsync().WaitAsync(Timeout);
        return machine;
    }

    // The work fails after it was started, so the trigger only fails when it awaited the work.
    private static async Task ShouldAwaitAsync(AsyncSnippetMachine machine, Func<Task> trigger, AsyncSnippetMachine.Worker worker)
    {
        var running = trigger();
        worker.Release.SetException(new InvalidOperationException("Work failed"));

        await FluentActions.Awaiting(() => running.WaitAsync(Timeout)).Should().ThrowAsync<InvalidOperationException>().WithMessage("Work failed");
        await FluentActions.Awaiting(() => machine.StateMachineFailure.WaitAsync(Timeout)).Should().ThrowAsync<InvalidOperationException>().WithMessage("Work failed");
    }

    [TestMethod]
    public async Task ConfigureAwaitAction_IsAwaited()
    {
        var machine = await CreateAsync(null);
        await ShouldAwaitAsync(machine, machine.Configured, machine.Required);
    }

    [TestMethod]
    public async Task NullConditionalAction_IsAwaited()
    {
        var worker = new AsyncSnippetMachine.Worker();
        var machine = await CreateAsync(worker);
        await ShouldAwaitAsync(machine, machine.NullConditional, worker);
    }

    [TestMethod]
    public async Task NullConditionalValueTaskAction_IsAwaited()
    {
        var worker = new AsyncSnippetMachine.Worker();
        var machine = await CreateAsync(worker);
        await ShouldAwaitAsync(machine, machine.NullConditionalValue, worker);
    }

    [TestMethod]
    public async Task NullConditionalSnippets_DoNothingWhenNull()
    {
        var machine = await CreateAsync(null);

        await machine.NullConditional().WaitAsync(Timeout);
        await machine.NullConditionalValue().WaitAsync(Timeout);
        await machine.Guarded().WaitAsync(Timeout);
        await machine.Noop().WaitAsync(Timeout);

        machine.Count.Should().Be(0);
        machine.StateMachineFailure.IsCompleted.Should().BeFalse();
    }

    [TestMethod]
    [DataRow(true, 1)]
    [DataRow(false, 0)]
    public async Task NullConditionalCondition_UsesAwaitedResult(bool allowed, int expectedCount)
    {
        var worker = new AsyncSnippetMachine.Worker();
        var machine = await CreateAsync(worker);
        worker.Release.SetResult(allowed);

        await machine.Guarded().WaitAsync(Timeout);

        machine.Count.Should().Be(expectedCount);
    }
}
