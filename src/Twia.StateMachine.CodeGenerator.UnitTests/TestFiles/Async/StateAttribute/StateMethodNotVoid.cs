---
Name: Async - 'SMG0013 - State Method Not Void'
Output: Source
Diagnostics:
- SMG0013, 12, 26, "State2"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    private partial void State2();
}
