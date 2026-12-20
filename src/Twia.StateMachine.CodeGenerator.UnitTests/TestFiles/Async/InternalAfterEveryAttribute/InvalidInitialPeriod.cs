---
Name: Async - 'SMG0012 - Invalid Initial Delay for InternalAfterEveryAttribute'
Output: Source
Diagnostics:
- SMG0012, 10, 57, "a", "State1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalAfterEvery("PT1M", "Work()", InitialDelay = "a")]
    private partial global::System.Threading.Tasks.Task State1();

    private void Work()
    {
        // Do nothing
    }
}
