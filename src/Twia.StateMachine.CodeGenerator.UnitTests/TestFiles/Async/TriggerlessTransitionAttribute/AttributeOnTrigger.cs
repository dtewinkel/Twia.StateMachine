---
Name: Async - 'SMG0004 - TriggerlessTransitionAttribute on a trigger'
Output: Source
Diagnostics:
- SMG0006, 13, 56, Trigger1
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    [TriggerlessTransition(nameof(State1))]
    public partial global::System.Threading.Tasks.Task Trigger1();

}
