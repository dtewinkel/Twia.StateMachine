---
Name: Async - 'Multiple InternalTransitionAttributes'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalTransition(nameof(Trigger1), "Work1()")]
    [InternalTransition(nameof(Trigger3), "Work2()")]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    [InternalTransition(nameof(Trigger2), "Work1()")]
    private partial global::System.Threading.Tasks.Task State2();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger2();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger3();

    private void Work1()
    {
        // Do nothing
    }

    private void Work2()
    {
        // Do nothing
    }
}
