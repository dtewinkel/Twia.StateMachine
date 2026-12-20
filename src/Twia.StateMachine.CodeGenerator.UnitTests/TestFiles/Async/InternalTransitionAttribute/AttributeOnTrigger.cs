---
Name: Async - 'SMG0004 - InternalTransitionAttribute on a trigger'
Output: Source
Diagnostics:
- SMG0006, 13, 56, Trigger1
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    [InternalTransition(nameof(Trigger1), "DoSomething()")]
    public partial global::System.Threading.Tasks.Task Trigger1();

    private void DoSomething()
    {
        // Do something.
    }
}
