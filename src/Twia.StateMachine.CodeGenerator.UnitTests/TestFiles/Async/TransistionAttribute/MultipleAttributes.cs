---
Name: Async - 'Multiple TransitionAttributes'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [Transition(nameof(Trigger1), nameof(State2))]
    [Transition(nameof(Trigger3), nameof(State1))]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    [Transition(nameof(Trigger2), nameof(State1))]
    private partial global::System.Threading.Tasks.Task State2();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger2();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger3();
}
