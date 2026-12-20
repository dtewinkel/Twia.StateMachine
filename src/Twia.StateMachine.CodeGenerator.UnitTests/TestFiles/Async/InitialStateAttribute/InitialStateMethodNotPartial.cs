---
Name: Async - 'SMG0007 - InitialState Method Not Partial'
Output: Source
Diagnostics:
- SMG0007, 9, 54, "State1"
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    public async global::System.Threading.Tasks.Task State1()
    {
    }
}
