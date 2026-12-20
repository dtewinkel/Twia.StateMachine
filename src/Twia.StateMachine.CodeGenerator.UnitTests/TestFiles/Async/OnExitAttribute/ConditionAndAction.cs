---
Name: Async - 'Condition and Action on OnExitAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [OnExit($"{nameof(DoAction)}()", Condition = $"{nameof(HasCondition)}()")]
    [Transition(nameof(Trigger1), nameof(State1))]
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
