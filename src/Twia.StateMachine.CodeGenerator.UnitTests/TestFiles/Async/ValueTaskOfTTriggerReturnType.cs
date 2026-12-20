---
Name: 'SMG0014 - ValueTask of T trigger return type is not supported'
Output: Source
Diagnostics:
- SMG0007, 12, 59, "Trigger1"
- SMG0014, 12, 59, "Trigger1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    public global::System.Threading.Tasks.ValueTask<bool> Trigger1()
    {
        return global::System.Threading.Tasks.ValueTask.FromResult(true);
    }
}
