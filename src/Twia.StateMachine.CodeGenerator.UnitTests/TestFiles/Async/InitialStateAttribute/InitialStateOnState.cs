---
Name: Async - 'InitialState on a State with a StateAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [State]
    private partial global::System.Threading.Tasks.Task State1();
}
