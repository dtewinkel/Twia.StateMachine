using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Twia.StateMachine.IntegrationTests;

[AsyncStateMachine(Observable = true)]
public partial class AsyncBehaviorMachine
{
    private readonly ConcurrentQueue<string> _log = new();

    public IReadOnlyList<string> Log => [.. _log];

    public bool Allowed { get; set; }

    public int Ticks;

    public int OnceTicks;

    public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private void Record(string message) => _log.Enqueue(message);

    [Trigger]
    public partial Task Start();

    [Trigger]
    public partial Task Cancel();

    [Trigger]
    public partial Task Next();

    [Trigger]
    public partial Task Go();

    [Trigger]
    public partial Task Stop();

    [Trigger]
    public partial Task Block();

    [Trigger]
    public partial Task T1();

    [Trigger]
    public partial Task T2();

    [Trigger]
    public partial Task T3();

    [InitialState]
    [Transition(nameof(Start), nameof(Waiting))]
    [Transition(nameof(Next), nameof(Entered), Action = "Record(\"action\")")]
    [Transition(nameof(Go), nameof(Chain1), Condition = "Allowed")]
    [Transition(nameof(Block), nameof(Blocker))]
    [Transition(nameof(T1), nameof(Ticking))]
    [Transition(nameof(T2), nameof(Once))]
    [Transition(nameof(T3), nameof(Guarded))]
    [OnExit("Record(\"exit Idle\")")]
    private partial Task Idle();

    [Transition(nameof(Cancel), nameof(Idle))]
    [TransitionAfter("0:00:00.500", nameof(Done))]
    [State]
    private partial Task Waiting();

    [OnEntry("Record(\"enter Done\")")]
    [State]
    private partial Task Done();

    [OnEntry("Record(\"enter Entered\")")]
    [State]
    private partial Task Entered();

    [Transition(nameof(Stop), nameof(Idle))]
    [InternalAfterEvery("0:00:00.050", "System.Threading.Interlocked.Increment(ref Ticks)")]
    [State]
    private partial Task Ticking();

    [Transition(nameof(Stop), nameof(Idle))]
    [InternalAfter("0:00:00.050", "System.Threading.Interlocked.Increment(ref OnceTicks)")]
    [State]
    private partial Task Once();

    [Transition(nameof(Stop), nameof(Idle))]
    [TransitionAfter("0:00:00.050", nameof(Done), Condition = "Allowed")]
    [State]
    private partial Task Guarded();

    [TriggerlessTransition(nameof(Chain2))]
    [OnEntry("Record(\"enter Chain1\")")]
    [State]
    private partial Task Chain1();

    [TriggerlessTransition(nameof(Chain3), Condition = "Allowed")]
    [OnEntry("Record(\"enter Chain2\")")]
    [State]
    private partial Task Chain2();

    [OnEntry("Record(\"enter Chain3\")")]
    [State]
    private partial Task Chain3();

    [InternalTransition(nameof(T1), "Record(\"T1\")")]
    [InternalTransition(nameof(T2), "Record(\"T2\")")]
    [InternalTransition(nameof(T3), "Record(\"T3\")")]
    [OnEntry("Gate.Task")]
    [State]
    private partial Task Blocker();
}

[AsyncStateMachine]
public partial class AsyncInterleaveMachine
{
    private readonly ConcurrentQueue<string> _log = new();

    public IReadOnlyList<string> Log => [.. _log];

    public CancellationToken Captured { get; private set; }

    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private void Record(string message) => _log.Enqueue(message);

    private void Capture(CancellationToken token) => Captured = token;

    private async Task SlowAsync()
    {
        Entered.SetResult();
        await Gate.Task;
        Record("slow");
    }

    [Trigger]
    public partial Task Slow();

    [Trigger]
    public partial Task Quick();

    [Trigger]
    public partial Task Go(CancellationToken cancellationToken);

    [State, InitialState]
    [InternalTransition(nameof(Slow), "SlowAsync()")]
    [InternalTransition(nameof(Quick), "Record(\"quick\")")]
    [InternalAfter("01:00:00", "Record(\"timer\")")]
    [Transition(nameof(Go), nameof(Target), Action = "Capture(token)")]
    private partial Task Timed(CancellationToken token);

    [State]
    private partial Task Target();
}

[TestClass]
public class AsyncBehaviorTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static async Task<AsyncBehaviorMachine> CreateAsync()
    {
        var machine = new AsyncBehaviorMachine();
        await machine.InitializeStateMachineAsync().WaitAsync(Timeout);
        return machine;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var cts = new CancellationTokenSource(Timeout);
        while (!condition())
        {
            await Task.Delay(10, cts.Token);
        }
    }

    [TestMethod]
    public async Task TransitionAfter_FiresAndMovesToTargetState()
    {
        var machine = await CreateAsync();

        await machine.Start().WaitAsync(Timeout);
        machine.CurrentState.Should().Be(AsyncBehaviorMachine.State.Waiting);

        // CurrentState changes before the entry action runs, so wait for the entry action itself.
        await WaitUntilAsync(() => machine.Log.Contains("enter Done"));
        machine.CurrentState.Should().Be(AsyncBehaviorMachine.State.Done);
        machine.Log.Should().Equal("exit Idle", "enter Done");
    }

    [TestMethod]
    public async Task TransitionAfter_IsCancelledWhenStateIsLeftEarly()
    {
        var machine = await CreateAsync();
        await machine.Start().WaitAsync(Timeout);

        await machine.Cancel().WaitAsync(Timeout);
        await Task.Delay(800);

        machine.CurrentState.Should().Be(AsyncBehaviorMachine.State.Idle);
        machine.Log.Should().NotContain("enter Done");
    }

    [TestMethod]
    public async Task TransitionAfter_WithFalseCondition_DoesNotTransition()
    {
        var machine = await CreateAsync();
        await machine.T3().WaitAsync(Timeout);

        await Task.Delay(300);

        machine.CurrentState.Should().Be(AsyncBehaviorMachine.State.Guarded);
    }

    [TestMethod]
    public async Task TransitionAfter_WithTrueCondition_Transitions()
    {
        var machine = await CreateAsync();
        machine.Allowed = true;
        await machine.T3().WaitAsync(Timeout);

        await WaitUntilAsync(() => machine.CurrentState == AsyncBehaviorMachine.State.Done);
    }

    [TestMethod]
    public async Task InternalAfterEvery_RepeatsWithoutLeavingState_AndStopsAfterStateChange()
    {
        var machine = await CreateAsync();
        await machine.T1().WaitAsync(Timeout);

        await WaitUntilAsync(() => Volatile.Read(ref machine.Ticks) >= 3);
        machine.CurrentState.Should().Be(AsyncBehaviorMachine.State.Ticking);

        await machine.Stop().WaitAsync(Timeout);
        var ticksAfterStop = Volatile.Read(ref machine.Ticks);
        await Task.Delay(300);

        Volatile.Read(ref machine.Ticks).Should().Be(ticksAfterStop);
        machine.CurrentState.Should().Be(AsyncBehaviorMachine.State.Idle);
    }

    [TestMethod]
    public async Task InternalAfter_FiresOnceAndStaysInState()
    {
        var machine = await CreateAsync();
        await machine.T2().WaitAsync(Timeout);

        await WaitUntilAsync(() => Volatile.Read(ref machine.OnceTicks) >= 1);
        await Task.Delay(300);

        Volatile.Read(ref machine.OnceTicks).Should().Be(1);
        machine.CurrentState.Should().Be(AsyncBehaviorMachine.State.Once);
    }

    [TestMethod]
    public async Task Transition_RunsExitThenActionThenEntry()
    {
        var machine = await CreateAsync();

        await machine.Next().WaitAsync(Timeout);

        machine.Log.Should().Equal("exit Idle", "action", "enter Entered");
    }

    [TestMethod]
    public async Task Transition_WithFalseCondition_IsIgnored()
    {
        var machine = await CreateAsync();

        await machine.Go().WaitAsync(Timeout);

        machine.CurrentState.Should().Be(AsyncBehaviorMachine.State.Idle);
        machine.Log.Should().BeEmpty();
    }

    [TestMethod]
    public async Task TriggerlessTransitions_AreChainedInOrder()
    {
        var machine = await CreateAsync();
        machine.Allowed = true;

        await machine.Go().WaitAsync(Timeout);

        machine.CurrentState.Should().Be(AsyncBehaviorMachine.State.Chain3);
        machine.Log.Should().Equal("exit Idle", "enter Chain1", "enter Chain2", "enter Chain3");
    }

    [TestMethod]
    public async Task PostedTriggers_AreProcessedInPostOrderAfterRunningTrigger()
    {
        var machine = await CreateAsync();
        var blocking = machine.Block();
        await WaitUntilAsync(() => machine.CurrentState == AsyncBehaviorMachine.State.Blocker);

        machine.PostT1();
        machine.PostT2();
        var last = machine.T3();
        machine.Log.Should().NotContain("T1");

        machine.Gate.SetResult();
        await last.WaitAsync(Timeout);
        await blocking.WaitAsync(Timeout);

        machine.Log.Should().Equal("exit Idle", "T1", "T2", "T3");
    }

    [TestMethod]
    public async Task Observable_ReportsStateChangesInOrder()
    {
        var machine = new AsyncBehaviorMachine();
        var events = new ConcurrentQueue<StateChangedEventArgs<AsyncBehaviorMachine.State>>();
        machine.OnStateChanged += (_, e) => events.Enqueue(e);

        await machine.InitializeStateMachineAsync().WaitAsync(Timeout);
        await machine.Start().WaitAsync(Timeout);
        await machine.Cancel().WaitAsync(Timeout);

        var list = events.ToList();
        list.Select(e => e.ToState).Should().Equal(
            AsyncBehaviorMachine.State.Idle,
            AsyncBehaviorMachine.State.Waiting,
            AsyncBehaviorMachine.State.Idle);
        list[0].FromState.Should().BeNull();
        list[0].Reason.Should().Be("Initial");
        list[1].FromState.Should().Be(AsyncBehaviorMachine.State.Idle);
        list[2].FromState.Should().Be(AsyncBehaviorMachine.State.Waiting);
    }

    [TestMethod]
    public async Task TimerTrigger_IsQueuedInFifoOrderWithOtherTriggers()
    {
        var machine = new AsyncInterleaveMachine();
        await machine.InitializeStateMachineAsync().WaitAsync(Timeout);
        var slow = machine.Slow();
        await machine.Entered.Task.WaitAsync(Timeout);

        AsyncQueuedTimerTests.InvokeTimer(machine, "_TimedAfter1", 1);
        machine.PostQuick();
        machine.Log.Should().BeEmpty();

        machine.Gate.SetResult();
        await slow.WaitAsync(Timeout);
        await WaitUntilAsync(() => machine.Log.Count >= 3);

        machine.Log.Should().Equal("slow", "timer", "quick");
    }

    [TestMethod]
    public async Task CancellationToken_FlowsFromTriggerToStateMethod()
    {
        var machine = new AsyncInterleaveMachine();
        await machine.InitializeStateMachineAsync().WaitAsync(Timeout);
        using var cancellation = new CancellationTokenSource();

        await machine.Go(cancellation.Token).WaitAsync(Timeout);

        machine.Captured.Should().Be(cancellation.Token);
    }
}