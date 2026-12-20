---
Name: Async - 'SMG0004 - State cannot be a trigger'
Output: Source
Diagnostics:
- SMG0004, 13, 56, State2 
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [State]
    [Trigger]
    public partial global::System.Threading.Tasks.Task State2();

}
