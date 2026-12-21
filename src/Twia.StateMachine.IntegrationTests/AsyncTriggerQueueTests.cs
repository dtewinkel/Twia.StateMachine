using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Twia.StateMachine.IntegrationTests;

[AsyncStateMachine]
public partial class AsyncQueuedStateMachine
{
    public Func<Task> FirstAction { get; set; } = () => Task.CompletedTask;
    public Func<Task> SecondAction { get; set; } = () => Task.CompletedTask;
    public Func<Task> ThirdAction { get; set; } = () => Task.CompletedTask;
    public Func<Task> InitialAction { get; set; } = () => Task.CompletedTask;

    [Trigger]
    public partial Task First();

    [Trigger]
    public partial Task Second(CancellationToken cancellationToken = default);

    [Trigger]
    public partial Task Third();

    [InitialState]
    [OnEntry("InitialAction()")]
    [InternalTransition(nameof(First), "FirstAction()")]
    [InternalTransition(nameof(Second), "SecondAction()")]
    [InternalTransition(nameof(Third), "ThirdAction()")]
    private partial Task Ready();
}

[TestClass]
public class AsyncTriggerQueueTests
{
    private static TaskCompletionSource<bool> Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [TestMethod]
    public async Task CallersCompleteIndependentlyInFifoOrder()
    {
        var machine = new AsyncQueuedStateMachine();
        var firstEntered = Signal();
        var releaseFirst = Signal();
        var secondEntered = Signal();
        var releaseSecond = Signal();
        var order = new List<int>();
        machine.FirstAction = async () =>
        {
            order.Add(1);
            firstEntered.SetResult(true);
            await releaseFirst.Task;
        };
        machine.SecondAction = async () =>
        {
            order.Add(2);
            secondEntered.SetResult(true);
            await releaseSecond.Task;
        };
        machine.ThirdAction = () => { order.Add(3); return Task.CompletedTask; };
        await machine.InitializeStateMachineAsync();

        var first = machine.First();
        await firstEntered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var second = machine.Second();
        var third = machine.Third();
        releaseFirst.SetResult(true);
        try
        {
            await secondEntered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await first.WaitAsync(TimeSpan.FromSeconds(10));
            second.IsCompleted.Should().BeFalse();
            third.IsCompleted.Should().BeFalse();
            order.Should().Equal(1, 2);
        }
        finally
        {
            releaseSecond.TrySetResult(true);
        }
        await Task.WhenAll(second, third).WaitAsync(TimeSpan.FromSeconds(10));
        order.Should().Equal(1, 2, 3);
    }

    [TestMethod]
    public async Task ConcurrentProducersNeverOverlapAndDoNotLoseRequests()
    {
        var machine = new AsyncQueuedStateMachine();
        var active = 0;
        var maximum = 0;
        var count = 0;
        machine.FirstAction = async () =>
        {
            var current = Interlocked.Increment(ref active);
            maximum = Math.Max(maximum, current);
            await Task.Yield();
            Interlocked.Increment(ref count);
            Interlocked.Decrement(ref active);
        };
        await machine.InitializeStateMachineAsync();
        for (var round = 0; round < 10; round++)
        {
            var tasks = new Task[50];
            for (var i = 0; i < tasks.Length; i++) tasks[i] = Task.Run(() => machine.First());
            await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(10));
        }
        count.Should().Be(500);
        maximum.Should().Be(1);
    }

    [TestMethod]
    public async Task NestedPostsRunAfterCurrentActionAndNestedWaitsAreRejected()
    {
        var machine = new AsyncQueuedStateMachine();
        var posted = Signal();
        var order = new List<int>();
        machine.FirstAction = async () =>
        {
            order.Add(1);
            Func<Task> nested = () => machine.Third();
            await nested.Should().ThrowAsync<InvalidOperationException>();
            machine.PostSecond();
            order.Add(2);
        };
        machine.SecondAction = () => { order.Add(3); posted.SetResult(true); return Task.CompletedTask; };
        await machine.InitializeStateMachineAsync();
        await machine.First().WaitAsync(TimeSpan.FromSeconds(10));
        await posted.Task.WaitAsync(TimeSpan.FromSeconds(10));
        order.Should().Equal(1, 2, 3);
    }

    [TestMethod]
    public async Task CanceledQueuedRequestIsSkippedWithoutFaultingMachine()
    {
        var machine = new AsyncQueuedStateMachine();
        var entered = Signal();
        var release = Signal();
        var secondCount = 0;
        machine.FirstAction = async () => { entered.SetResult(true); await release.Task; };
        machine.SecondAction = () => { secondCount++; return Task.CompletedTask; };
        await machine.InitializeStateMachineAsync();
        var first = machine.First();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        using var cancellation = new CancellationTokenSource();
        var second = machine.Second(cancellation.Token);
        cancellation.Cancel();
        release.SetResult(true);
        await first.WaitAsync(TimeSpan.FromSeconds(10));
        Func<Task> canceled = () => second;
        await canceled.Should().ThrowAsync<OperationCanceledException>();
        await machine.Third().WaitAsync(TimeSpan.FromSeconds(10));
        secondCount.Should().Be(0);
        machine.StateMachineFailure.IsCompleted.Should().BeFalse();
    }

    [TestMethod]
    public async Task ProcessingFailureFaultsOwnAndPendingRequestsAndRejectsNewRequests()
    {
        var machine = new AsyncQueuedStateMachine();
        var entered = Signal();
        var release = Signal();
        var expected = new InvalidOperationException("Action failed");
        machine.FirstAction = async () => { entered.SetResult(true); await release.Task; throw expected; };
        await machine.InitializeStateMachineAsync();
        var first = machine.First();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var pending = machine.Second();
        release.SetResult(true);
        Func<Task> failed = () => first;
        Func<Task> queued = () => pending;
        Func<Task> failure = () => machine.StateMachineFailure;
        await failed.Should().ThrowAsync<InvalidOperationException>().WithMessage("Action failed");
        await queued.Should().ThrowAsync<InvalidOperationException>().WithMessage("Action failed");
        await failure.Should().ThrowAsync<InvalidOperationException>().WithMessage("Action failed");
        Func<Task> next = () => machine.Third();
        await next.Should().ThrowAsync<InvalidOperationException>().WithMessage("The state machine has faulted.");
    }

    [TestMethod]
    public async Task PostedFailureIsObservableWithoutAWaitingTriggerCaller()
    {
        var machine = new AsyncQueuedStateMachine();
        machine.FirstAction = () => throw new InvalidOperationException("Posted action failed");
        await machine.InitializeStateMachineAsync();
        machine.PostFirst();
        Func<Task> failure = () => machine.StateMachineFailure.WaitAsync(TimeSpan.FromSeconds(10));
        await failure.Should().ThrowAsync<InvalidOperationException>().WithMessage("Posted action failed");
        Action next = () => machine.PostThird();
        next.Should().Throw<InvalidOperationException>().WithMessage("The state machine has faulted.");
    }

    [TestMethod]
    public async Task CancellationDuringExecutionWaitsForActionAndFaultsMachine()
    {
        var machine = new AsyncQueuedStateMachine();
        var entered = Signal();
        var release = Signal();
        using var cancellation = new CancellationTokenSource();
        var thirdCount = 0;
        machine.SecondAction = async () =>
        {
            entered.SetResult(true);
            await release.Task;
            cancellation.Token.ThrowIfCancellationRequested();
        };
        machine.ThirdAction = () => { thirdCount++; return Task.CompletedTask; };
        await machine.InitializeStateMachineAsync();
        var second = machine.Second(cancellation.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var third = machine.Third();
        cancellation.Cancel();
        second.IsCompleted.Should().BeFalse();
        third.IsCompleted.Should().BeFalse();
        release.SetResult(true);
        Func<Task> canceled = () => second.WaitAsync(TimeSpan.FromSeconds(10));
        Func<Task> pending = () => third.WaitAsync(TimeSpan.FromSeconds(10));
        Func<Task> failure = () => machine.StateMachineFailure.WaitAsync(TimeSpan.FromSeconds(10));
        await canceled.Should().ThrowAsync<OperationCanceledException>();
        await pending.Should().ThrowAsync<OperationCanceledException>();
        await failure.Should().ThrowAsync<OperationCanceledException>();
        thirdCount.Should().Be(0);
    }

    [TestMethod]
    public async Task InitializationIsSerializedAndRejectsConcurrentInitializationAndTriggers()
    {
        var machine = new AsyncQueuedStateMachine();
        var entered = Signal();
        var release = Signal();
        machine.InitialAction = async () => { entered.SetResult(true); await release.Task; };
        var initialization = machine.InitializeStateMachineAsync();
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try
        {
            Action duplicate = () => machine.InitializeStateMachineAsync();
            duplicate.Should().Throw<InvalidOperationException>();
            Func<Task> premature = () => machine.First();
            await premature.Should().ThrowAsync<InvalidOperationException>();
        }
        finally
        {
            release.TrySetResult(true);
        }
        await initialization.WaitAsync(TimeSpan.FromSeconds(10));
        await machine.First().WaitAsync(TimeSpan.FromSeconds(10));
    }
}
