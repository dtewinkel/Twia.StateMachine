---
Name: Async - 'Multiple OnEntryAttributes'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [OnEntry("Work1()")]
    [OnEntry("Work2()")]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    [OnEntry("Work1()")]
    private partial global::System.Threading.Tasks.Task State2();

    private void Work1()
    {
        // Do nothing
    }

    private void Work2()
    {
        // Do nothing
    }
}
