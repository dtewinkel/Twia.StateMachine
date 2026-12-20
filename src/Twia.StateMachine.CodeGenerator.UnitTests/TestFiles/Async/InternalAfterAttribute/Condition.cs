---
Name: Async - 'Condition on InternalAfterAttribute'
Output: Source
---

#pragma warning disable CS1591

namespace Twia.StateMachine.CodeGenerator.UnitTests;

[AsyncStateMachine]
public partial class UnitTestStateMachine
{
    [InitialState]
    [InternalAfter("00:01:02", "Work()", Condition = $"{nameof(HasCondition)}()")]
    private partial global::System.Threading.Tasks.Task State1();

    private bool HasCondition()
    {
        return true;
    }

    private void Work()
    {
        // Do nothing
    }
}
