---
Name: Async - 'SMG0013 - InitialState Method Not Void'
Output: Source
Diagnostics:
- SMG0013, 9, 25, "State1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    public partial void State1();
}
