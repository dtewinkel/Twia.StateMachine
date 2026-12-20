---
Name: Async - 'Condition and Action on InternalAfterEveryAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalAfterEvery("00:01:02", $"{nameof(DoAction)}()", Condition = $"{nameof(HasCondition)}()")]
    private partial global::System.Threading.Tasks.Task State1();

    private bool HasCondition()
    {
        return true;
    }

    private void DoAction()
    {
        // Do something useful here.
    }
}
