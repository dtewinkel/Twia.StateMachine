---
Name: Async - 'Action on TransitionAfterAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [TransitionAfter("00:01:02", nameof(State1), Action = $"{nameof(DoAction)}()")]
    private partial global::System.Threading.Tasks.Task State1();

    private void DoAction()
    {
        // Do something useful here.
    }
}
