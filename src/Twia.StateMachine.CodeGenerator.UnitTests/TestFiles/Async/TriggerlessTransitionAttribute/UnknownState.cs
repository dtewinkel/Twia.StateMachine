---
Name: Async - 'SMG0011 - Unknown state name in TriggerlessTransitionAttribute'
Output: Source
Diagnostics:
- SMG0011, 10, 57, UnknownState, State1
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [TriggerlessTransition("UnknownState")]
    private partial global::System.Threading.Tasks.Task State1();
}
