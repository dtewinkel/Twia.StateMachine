---
Name: Async action and condition snippets
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [Transition(nameof(Trigger1), nameof(State2), Condition = $"{nameof(HasCondition)}()", Action = $"await {nameof(DoAction)}()")]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    private partial global::System.Threading.Tasks.Task State2();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();

    private global::System.Threading.Tasks.Task<bool> HasCondition()
    {
        return global::System.Threading.Tasks.Task.FromResult(true);
    }

    private global::System.Threading.Tasks.Task DoAction()
    {
        return global::System.Threading.Tasks.Task.CompletedTask;
    }
}
