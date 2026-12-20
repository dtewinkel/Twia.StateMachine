---
Name: Async - 'SMG0002 - Multiple InitialStates'
Output: Source
Diagnostics:
- SMG0002, 12, 57, "State2", "State1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [InitialState]
    private partial global::System.Threading.Tasks.Task State2();
}
