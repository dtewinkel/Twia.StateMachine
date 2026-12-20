---
Name: Async - 'SMG0015 - InitialState Method With Parameters'
Output: Source
Diagnostics:
- SMG0015, 9, 57, "State1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1(string name);
}
