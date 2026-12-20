---
Name: Async - 'SMG0004 - InitialState cannot be a trigger'
Output: Source
Diagnostics:
- SMG0004, 10, 56, "State1" 
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [Trigger]
    public partial global::System.Threading.Tasks.Task State1();
}
