---
Name: Async - 'SMG0003 - Observable on a StateMachine with only triggers'
Output: Source
Diagnostics:
- SMG0003, 6 , 24, UnitTestStateMachine
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine(Observable = true)]
internal partial class UnitTestStateMachine
{
    [Trigger]
    public partial global::System.Threading.Tasks.Task ButtonPressed();
}