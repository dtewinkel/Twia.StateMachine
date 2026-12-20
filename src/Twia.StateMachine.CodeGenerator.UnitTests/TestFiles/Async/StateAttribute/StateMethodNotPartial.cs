---
Name: Async - 'SMG0007 - State Method Not Partial'
Output: Source
Diagnostics:
- SMG0007, 12, 55, "State2"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    private async global::System.Threading.Tasks.Task State2()
    {
    }
}
