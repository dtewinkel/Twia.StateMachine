---
Name: Async - 'SMG0005 - InternalTransitionAttribute not on a state'
Output: Source
Diagnostics:
- SMG0005, 15, 17, Method1
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    [InternalTransition(nameof(Trigger1), "DoSomething()")]
    public bool Method1(string name)
    {
        return name == "Method1";
    }

    private void DoSomething()
    {
        // Do something.
    }
}
