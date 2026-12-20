---
Name: Async - 'Action on OnEntryAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [OnEntry($"{nameof(DoAction)}()")]
    private partial global::System.Threading.Tasks.Task State1();

    private void DoAction()
    {
        // Do something useful here.
    }
}
