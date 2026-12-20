---
Name: Async - 'SMG0013 - Trigger Method Not Void'
Output: Source
Diagnostics:
- SMG0013, 12, 26, "Trigger1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    private partial void Trigger1();
}
