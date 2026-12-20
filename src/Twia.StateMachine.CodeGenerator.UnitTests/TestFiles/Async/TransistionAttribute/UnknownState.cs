---
Name: Async - 'SMG0011 - Unknown state name in TransitionAttribute'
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
    [Transition(nameof(Trigger1), "UnknownState")]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();
}
