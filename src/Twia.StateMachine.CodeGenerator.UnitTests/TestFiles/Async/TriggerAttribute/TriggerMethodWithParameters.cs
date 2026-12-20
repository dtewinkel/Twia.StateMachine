---
Name: Async - 'SMG0015 - Trigger Method With Parameters'
Output: Source
Diagnostics:
- SMG0015, 12, 57, "Trigger1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    private partial global::System.Threading.Tasks.Task Trigger1(string name);
}
