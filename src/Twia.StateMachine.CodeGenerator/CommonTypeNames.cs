namespace Twia.StateMachine.CodeGenerator;

public class CommonTypeNames
{
    public const string Void = "void";

    public const string Bool = "bool";

    public const string String = "string";

    public const string Object = "object";

    public const string Long = "long";

    public const string Task = "global::System.Threading.Tasks.Task";

    public const string ValueTaskPrefix = "global::System.Threading.Tasks.ValueTask";

    public const string CancellationToken = "global::System.Threading.CancellationToken";

    public const string SemaphoreSlim = "global::System.Threading.SemaphoreSlim";

    public const string Queue = "global::System.Collections.Generic.Queue";

    public const string TaskCompletionSource = "global::System.Threading.Tasks.TaskCompletionSource";

    public const string TaskCreationOptions = "global::System.Threading.Tasks.TaskCreationOptions";

    public const string Exception = "global::System.Exception";

    public const string OperationCanceledException = "global::System.OperationCanceledException";

    public const string AsyncLocal = "global::System.Threading.AsyncLocal";

    public const string TimeSpan = "global::System.TimeSpan";

    public const string Timer = "global::System.Threading.Timer";

    public const string ITimer = "global::System.Threading.ITimer";

    public const string Timeout = "global::System.Threading.Timeout";

    public const string List = "global::System.Collections.Generic.List";

    public const string InvalidOperationException = "global::System.InvalidOperationException";

    public const string EventHandler = "global::System.EventHandler";

    public const string StateChangedEventArgs = "global::Twia.StateMachine.StateChangedEventArgs";

    public const string GeneratedCodeAttribute = "global::System.CodeDom.Compiler.GeneratedCodeAttribute";
}