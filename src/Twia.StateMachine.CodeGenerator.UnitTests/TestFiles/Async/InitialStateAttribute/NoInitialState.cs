---
Name: Async - 'SMG0003 - No InitialState'
Output: Source
Diagnostics:
- SMG0003, 6, 22, UnitTestStateMachine
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [State]
    private partial global::System.Threading.Tasks.Task State1();
}
