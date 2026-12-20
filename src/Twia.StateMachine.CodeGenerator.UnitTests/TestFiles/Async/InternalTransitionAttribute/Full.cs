---
Name: Async - 'Observable, Actions, Conditions and multiple InternalTransitionAttributes'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine(Observable = true)]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalTransition(nameof(Trigger1), $"{nameof(Action1)}()", Condition = nameof(Condition1))]
    [InternalTransition(nameof(Trigger2), $"{nameof(Action2)}()", Condition = nameof(Condition2))]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    [InternalTransition(nameof(Trigger1), $"{nameof(Action1)}()", Condition = nameof(Condition2))]
    [InternalTransition(nameof(Trigger2), $"{nameof(Action2)}()")]
    private partial global::System.Threading.Tasks.Task State2();

    [State]
    [InternalTransition(nameof(Trigger1), $"{nameof(Action1)}()")]
    private partial global::System.Threading.Tasks.Task State3();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger2();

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
