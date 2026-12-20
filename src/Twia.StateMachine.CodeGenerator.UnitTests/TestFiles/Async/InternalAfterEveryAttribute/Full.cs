---
Name: Async - 'Observable, Actions, Conditions and multiple InternalAfterEveryAttributes'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine(Observable = true)]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalAfterEvery("00:01:02", $"{nameof(Action1)}()", Condition = nameof(Condition1), InitialDelay = "PT1M5S")]
    [InternalAfterEvery("00:01:03", $"{nameof(Action2)}()", Condition = nameof(Condition2))]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    [InternalAfterEvery("00:02:01", $"{nameof(Action1)}()", Condition = nameof(Condition2))]
    [InternalAfterEvery("00:02:03", $"{nameof(Action2)}()")]
    private partial global::System.Threading.Tasks.Task State2();

    [State]
    [InternalAfterEvery("00:03:01", $"{nameof(Action1)}()", InitialDelay = "PT1M6S")]
    private partial global::System.Threading.Tasks.Task State3();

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
