---
Name: Async - 'Single Trigger Method'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    private partial global::System.Threading.Tasks.Task State1();
    
    [Trigger]
    private partial global::System.Threading.Tasks.Task Trigger1();
}
