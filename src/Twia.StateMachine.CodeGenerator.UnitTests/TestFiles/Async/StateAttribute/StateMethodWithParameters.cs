---
Name: Async - 'SMG0015 - State Method With Parameters'
Output: Source
Diagnostics:
- SMG0015, 12, 57, "State2"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    private partial global::System.Threading.Tasks.Task State2(string name);
}
