---
Name: Async - StateMachine with observability disabled, and state not accessible
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine(Observable = false, StateAccessible = false)]
internal partial class UnitTestStateMachine
{
    public bool CanTransition { get; set; } = true;

    [Trigger]
    public partial global::System.Threading.Tasks.Task ButtonPressed();

    [State, InitialState]
    [Transition(nameof(ButtonPressed), nameof(On), Condition = "CanTransition == true", Action = "CanTransition = false")]
    internal partial global::System.Threading.Tasks.Task Off();

    [State]
    private partial global::System.Threading.Tasks.Task On();
}