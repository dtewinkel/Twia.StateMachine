---
Name: Async - 'SMG0007 - Trigger Method Not Partial'
Output: Source
Diagnostics:
- SMG0007, 12, 55, "Trigger1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    private async global::System.Threading.Tasks.Task Trigger1()
    {
    }
}
