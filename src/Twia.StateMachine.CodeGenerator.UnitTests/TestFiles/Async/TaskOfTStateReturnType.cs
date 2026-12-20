---
Name: 'SMG0013 - Task of T state return type is not supported'
Output: Source
Diagnostics:
- SMG0007, 9, 54, "State1"
- SMG0013, 9, 54, "State1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    public global::System.Threading.Tasks.Task<bool> State1()
    {
        return global::System.Threading.Tasks.Task.FromResult(true);
    }
}
