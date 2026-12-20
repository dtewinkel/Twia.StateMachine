---
Name: 'SMG0014 - ValueTask return type is not supported'
Output: Source
Diagnostics:
- SMG0014, 9, 61, "State1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    public partial global::System.Threading.Tasks.ValueTask State1();
}
