using System.Diagnostics;

namespace Twia.StateMachine;

/// <summary>
/// Indicate that the class is an asynchronous state machine and should have asynchronous state machine logic generated.
/// </summary>
/// <remarks>
/// <para>
/// The target type must be a class and be marked as partial. Use this attribute instead of <see cref="StateMachineAttribute"/>.
/// </para>
/// <para>
/// State and trigger methods must return <see cref="System.Threading.Tasks.Task"/>; <c>ValueTask</c> is not supported.
/// They may have a single optional <see cref="System.Threading.CancellationToken"/> parameter.
/// Actions and conditions can be synchronous or asynchronous; asynchronous ones (returning a task, or containing an <c>await</c>) are awaited.
/// </para>
/// <para>
/// This attribute is different from <c>System.Runtime.CompilerServices.AsyncStateMachineAttribute</c>. Be careful when both namespaces are imported.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class)]
[Conditional("INCLUDE_STATE_MACHINE_ATTRIBUTES")]
public class AsyncStateMachineAttribute : Attribute
{
    /// <summary>
    /// Add accessibility to the current state of the state machine. This allows external code to read the current state, but not change it.
    /// Default is true, which means the current state is accessible. Setting this to false will make the current state inaccessible.
    /// </summary>
    public bool StateAccessible { get; set; } = true;

    /// <summary>
    /// Create an OnStateChanged event that can be observed by external code.
    /// </summary>
    public bool Observable { get; set; } = false;
}
