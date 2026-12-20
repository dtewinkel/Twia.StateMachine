---
Name: Async - StateMachine not in a namespace
Output: Source
---

#pragma warning disable CS1591

using Twia.StateMachine;

[AsyncStateMachine]
internal partial class UnitTestStateMachine
{
    [InitialState]
    public partial global::System.Threading.Tasks.Task State1();

    [Trigger]
    public partial global::System.Threading.Tasks.Task Trigger1();
}