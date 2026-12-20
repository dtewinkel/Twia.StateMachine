---
Name: Async - 'Condition and Action on InternalTransitionAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalTransition(nameof(Trigger1), $"{nameof(DoAction)}()", Condition = $"{nameof(HasCondition)}()")]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    private bool HasCondition()
    {
        return true;
    }

    private void DoAction()
    {
        // Do something useful here.
    }
}
