---
Name: Async - 'Observable InternalAfterAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine(Observable = true)]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalAfter("00:01:02", "Work()")]
    private partial global::System.Threading.Tasks.Task State1();

    private void Work()
    {
        // Do nothing
    }
}
