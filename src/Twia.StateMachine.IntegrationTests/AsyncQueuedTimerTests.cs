using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Twia.StateMachine.IntegrationTests;

[AsyncStateMachine]
public partial class AsyncQueuedTimerMachine
{
    public Func<Task> Hold { get; set; } = () => Task.CompletedTask;
    public int Ticks { get; private set; }

    [Trigger]
    public partial Task Reenter();

    [Trigger]
    public partial Task Barrier();

    [Trigger]
    public partial Task Stop();

    [InitialState]
    [InternalAfterEvery("01:00:00", "Ticks++")]
    [Transition(nameof(Reenter), nameof(Ready), Action = "Hold()")]
    [Transition(nameof(Stop), nameof(Stopped))]
    private partial Task Ready();

    [State]
    private partial Task Stopped();
}

[TestClass]
public class AsyncQueuedTimerTests
{
    [TestMethod]
    public async Task QueuedTimerFromPreviousEntryIsIgnoredEvenWhenReenteringSameState()
    {
        var machine = new AsyncQueuedTimerMachine();
        var entered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        machine.Hold = async () => { entered.SetResult(true); await release.Task; };
        await machine.InitializeStateMachineAsync();
        try
        {
            var reenter = machine.Reenter();
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            InvokeTimer(machine, "_ReadyAfter1", 1);
            release.SetResult(true);
            await reenter.WaitAsync(TimeSpan.FromSeconds(10));
            await machine.Barrier().WaitAsync(TimeSpan.FromSeconds(10));
            machine.Ticks.Should().Be(0);

            InvokeTimer(machine, "_ReadyAfter1", 2);
            await machine.Barrier().WaitAsync(TimeSpan.FromSeconds(10));
            machine.Ticks.Should().Be(1);
        }
        finally
        {
            release.TrySetResult(true);
            await machine.Stop().WaitAsync(TimeSpan.FromSeconds(10));
        }
    }

    [TestMethod]
    public async Task ProcessingFailureDisposesTimers()
    {
        var machine = new AsyncQueuedTimerMachine();
        machine.Hold = () => throw new InvalidOperationException("Timer machine failed");
        await machine.InitializeStateMachineAsync();
        Func<Task> failure = () => machine.Reenter().WaitAsync(TimeSpan.FromSeconds(10));
        await failure.Should().ThrowAsync<InvalidOperationException>().WithMessage("Timer machine failed");
        Func<Task> machineFailure = () => machine.StateMachineFailure.WaitAsync(TimeSpan.FromSeconds(10));
        await machineFailure.Should().ThrowAsync<InvalidOperationException>();
        var timersField = machine.GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance)
            .Single(field => field.Name.EndsWith("_Timers", StringComparison.Ordinal));
        var timers = (System.Collections.ICollection)timersField.GetValue(machine)!;
        timers.Count.Should().Be(0);
    }

    // Invoke the timer callback deterministically rather than relying on wall-clock timer races.
    internal static void InvokeTimer(object machine, string triggerSuffix, long generation)
    {
        var type = machine.GetType();
        var callback = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Instance)
            .Single(method => method.Name.EndsWith("_TimerCallback", StringComparison.Ordinal));
        var triggerType = type.GetNestedTypes(BindingFlags.NonPublic)
            .Single(nested => nested.Name.EndsWith("_Trigger", StringComparison.Ordinal));
        var trigger = Enum.GetValues(triggerType).Cast<object>()
            .Single(value => value.ToString()!.EndsWith(triggerSuffix, StringComparison.Ordinal));
        var tupleType = typeof(ValueTuple<,>).MakeGenericType(triggerType, typeof(long));
        var state = Activator.CreateInstance(tupleType, trigger, generation);
        callback.Invoke(machine, [state]);
    }
}
