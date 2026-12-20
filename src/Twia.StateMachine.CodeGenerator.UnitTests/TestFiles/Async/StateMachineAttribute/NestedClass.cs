---
Name: Async - StateMachine in nested classes
Output: Source
---

namespace Twia.StateMachine.CodeGenerator.UnitTests;

#pragma warning disable CS1591

public partial class GrandParentClass
{
    public partial class ParentClass
    {
        [AsyncStateMachine]
        public partial class UnitTestStateMachine
        {
            [Trigger]
            public partial global::System.Threading.Tasks.Task ButtonPressed();

            #pragma warning disable CS1591
            [Transition("ButtonPressed", "Off")]
            [InitialState]
            private partial global::System.Threading.Tasks.Task Off();
        }
    }
}