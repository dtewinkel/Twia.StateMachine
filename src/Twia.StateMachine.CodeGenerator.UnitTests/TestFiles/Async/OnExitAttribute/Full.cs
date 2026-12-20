---
Name: Async - 'Observable, Conditions and multiple OnExitAttributes'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine(Observable = true)]
public partial class UnitTestStateMachine
{
    [InitialState]
    [OnExit($"{nameof(Action1)}()", Condition = nameof(Condition1))]
    [OnExit($"{nameof(Action2)}()", Condition = nameof(Condition2))]
    [Transition(nameof(Trigger1), nameof(State2))]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    [OnExit($"{nameof(Action1)}()", Condition = nameof(Condition2))]
    [OnExit($"{nameof(Action2)}()")]
    [Transition(nameof(Trigger1), nameof(State3))]
    private partial global::System.Threading.Tasks.Task State2();

    [State]
    [OnExit($"{nameof(Action1)}()")]
    [Transition(nameof(Trigger1), nameof(State1))]
    private partial global::System.Threading.Tasks.Task State3();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    public bool Condition1 => true;

    public bool Condition2 => false;

    private void Action1()
    {
        // do something;
    }

    private void Action2()
    {
        // do something;
    }
}
