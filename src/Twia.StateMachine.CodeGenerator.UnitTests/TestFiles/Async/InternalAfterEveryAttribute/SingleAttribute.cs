---
Name: Async - 'Single InternalAfterEveryAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalAfterEvery("00:01:02", "Work()")]
    private partial global::System.Threading.Tasks.Task State1();

    private void Work()
    {
        // Do nothing
    }
}
