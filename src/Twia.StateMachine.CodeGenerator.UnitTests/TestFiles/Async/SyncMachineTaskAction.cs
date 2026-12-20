---
Name: 'SMG0016 - Task-returning snippet requires async state machine'
Output: Source
Diagnostics:
- SMG0016, 10, 25, "State1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[StateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [OnEntry($"{nameof(DoAction)}()")]
    public partial void State1();

    private global::System.Threading.Tasks.Task DoAction()
    {
        return global::System.Threading.Tasks.Task.CompletedTask;
    }
}
