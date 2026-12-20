---
Name: Async - 'Observable InternalTransitionAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine(Observable = true)]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalTransition(nameof(Trigger1), "Work()")]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    private void Work()
    {
        // Do nothing
    }
}
