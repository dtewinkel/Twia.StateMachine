---
Name: Async - 'SMG0010 - Unknown trigger name in TransitionAttribute'
Output: Source
Diagnostics:
- SMG0010, 10, 57, Trigger1, State1
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [Transition("Trigger1", nameof(State1))]
    private partial global::System.Threading.Tasks.Task State1();
}
