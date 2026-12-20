---
Name: Async Task-returning action and condition snippets
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [Transition(nameof(Trigger1), nameof(State1), Condition = $"{nameof(HasCondition)}()", Action = $"{nameof(DoAction)}()")]
    [Transition(nameof(Trigger2), nameof(State1), Condition = $"await {nameof(HasCondition)}()", Action = $"{nameof(DoAction)}()")]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger2();

    private global::System.Threading.Tasks.Task<bool> HasCondition()
    {
        return global::System.Threading.Tasks.Task.FromResult(true);
    }

    private global::System.Threading.Tasks.Task DoAction()
    {
        return global::System.Threading.Tasks.Task.CompletedTask;
    }
}
