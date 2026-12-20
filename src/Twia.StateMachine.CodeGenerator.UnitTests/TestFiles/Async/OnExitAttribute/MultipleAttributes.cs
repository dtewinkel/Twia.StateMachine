---
Name: Async - 'Multiple OnExitAttributes'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [OnExit("Work1()")]
    [OnExit("Work2()")]
    [Transition(nameof(Trigger1), nameof(State2))]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    [OnExit("Work1()")]
    [Transition(nameof(Trigger2), nameof(State1))]
    private partial global::System.Threading.Tasks.Task State2();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger2();

    private void Work1()
    {
        // Do nothing
    }

    private void Work2()
    {
        // Do nothing
    }
}
