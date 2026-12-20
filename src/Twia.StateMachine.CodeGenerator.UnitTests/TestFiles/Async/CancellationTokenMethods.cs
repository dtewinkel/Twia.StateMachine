---
Name: Async state and trigger cancellation tokens
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1(global::System.Threading.CancellationToken cancellationToken);

    [State]
    private partial global::System.Threading.Tasks.Task State2(global::System.Threading.CancellationToken cancellationToken);

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1(global::System.Threading.CancellationToken cancellationToken);
}
