---
Name: Async - 'Single TriggerlessTransitionAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [TriggerlessTransition(nameof(State2))]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    private partial global::System.Threading.Tasks.Task State2();
}
