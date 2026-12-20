---
Name: Async - 'Observable TransitionAfterAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine(Observable = true)]
public partial class UnitTestStateMachine
{
    [InitialState]
    [TransitionAfter("00:01:02", nameof(State1))]
    private partial global::System.Threading.Tasks.Task State1();
}
