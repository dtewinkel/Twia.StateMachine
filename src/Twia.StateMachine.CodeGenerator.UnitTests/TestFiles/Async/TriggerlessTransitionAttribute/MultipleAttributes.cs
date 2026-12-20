---
Name: Async - 'Multiple TriggerlessTransitionAttributes'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [TriggerlessTransition(nameof(State2), Condition = nameof(CanTrigger))]
    [TriggerlessTransition(nameof(State3))]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    [TriggerlessTransition(nameof(State3))]
    private partial global::System.Threading.Tasks.Task State2();

    [State]
    private partial global::System.Threading.Tasks.Task State3();

    public bool CanTrigger => true;
}
