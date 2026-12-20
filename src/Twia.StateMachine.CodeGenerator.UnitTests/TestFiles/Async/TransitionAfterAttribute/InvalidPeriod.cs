---
Name: Async - 'SMG0012 - Invalid Period for TransistionAfterAttribute'
Output: Source
Diagnostics:
- SMG0012, 11, 57, "a", "State1"
- SMG0012, 11, 57, "-00:00:02", "State1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [TransitionAfter("a", "State1")]
    [TransitionAfter("-00:00:02", "State1")]
    private partial global::System.Threading.Tasks.Task State1();
}
