---
Name: Async - 'Action on TriggerlessTransitionAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [TriggerlessTransition(nameof(State2), Action = $"{nameof(DoAction)}()")]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    private partial global::System.Threading.Tasks.Task State2();

    private void DoAction()
    {
        // Do something useful here.
    }
}
