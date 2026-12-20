using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Twia.StateMachine.IntegrationTests;

[AsyncStateMachine]
public partial class AsyncSimpleStateMachine
{
    public int Count { get; private set; }

    [Trigger]
    public partial Task Go();

    [Trigger]
    public partial Task Back(CancellationToken cancellationToken);

    [OnEntry($"{nameof(CountAsync)}()", Condition = $"{nameof(IsAllowedAsync)}()")]
    [Transition(nameof(Go), nameof(State2))]
    [State, InitialState]
    private partial Task State1();

    [OnEntry("Count += 10")]
    [Transition(nameof(Back), nameof(State1))]
    [State]
    private partial Task State2(CancellationToken cancellationToken);

    private async Task CountAsync()
    {
        await Task.Yield();
        Count++;
    }

    private async Task<bool> IsAllowedAsync()
    {
        await Task.Yield();
        return true;
    }
}

[TestClass]
public class AsyncStateMachineTests
{
    [TestMethod]
    public async Task AsyncMachine_RunsAsyncActionsAndConditions()
    {
        var machine = new AsyncSimpleStateMachine();
        await machine.InitializeStateMachineAsync();
        machine.Count.Should().Be(1);

        await machine.Go();
        machine.Count.Should().Be(11);

        await machine.Back(CancellationToken.None);
        machine.Count.Should().Be(12);
    }
}
