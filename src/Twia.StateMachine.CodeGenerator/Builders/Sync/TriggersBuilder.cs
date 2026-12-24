namespace Twia.StateMachine.CodeGenerator.Builders.Sync;

public class TriggersBuilder : BuilderBase, ITriggersProvider
{
    private readonly CSharpDocumentWriter _document;
    private readonly TriggerMethodsProvider _triggerMethodsProvider;
    private readonly ClassCommonBuilder _classCommonBuilder;
    private readonly StatesBuilder _statesBuilder;
    private readonly bool _hasStates;
    private readonly bool _hasTriggers;

    public TriggersBuilder(CSharpDocumentWriter document, TriggerMethodsProvider triggerMethodsProvider, ClassCommonBuilder classCommonBuilder, StatesBuilder statesBuilder)
    {
        _document = document;
        _triggerMethodsProvider = triggerMethodsProvider;
        _classCommonBuilder = classCommonBuilder;
        _statesBuilder = statesBuilder;

        _hasTriggers = triggerMethodsProvider.TriggerNames.Any(name => !_statesBuilder.StateExists(name));
        _hasStates = statesBuilder.HasStates;

        UndefinedTrigger = classCommonBuilder.ToPrivateName("Undefined");
        TriggerEnumTypeName = classCommonBuilder.ToPrivateName("Trigger");
        LastTriggerFieldName = classCommonBuilder.ToPrivateName("LastTrigger");

        EntryTriggerName = classCommonBuilder.ToPrivateName("Entry");

        InvokeTriggerMethodName = classCommonBuilder.ToPrivateName($"InvokeTrigger{classCommonBuilder.AsyncSuffix}");
        DispatchTriggerMethodName = classCommonBuilder.ToPrivateName("DispatchTriggerAsync");
        LockFieldName = classCommonBuilder.ToPrivateName("Lock");
        LockHeldFieldName = classCommonBuilder.ToPrivateName("LockHeld");

        TriggerNames = [EntryTriggerName];
        IsEnabled = triggerMethodsProvider.IsEnabled || _statesBuilder.HasStates;
    }

    public string UndefinedTrigger { get; }

    public string TriggerEnumTypeName { get; }

    public string EntryTriggerName { get; }

    public string InvokeTriggerMethodName { get; }

    /// <summary>
    /// Async state machines only: the method that dispatches the trigger to the current state, without locking.
    /// </summary>
    public string DispatchTriggerMethodName { get; }

    /// <summary>
    /// Async state machines only: field with the short queue synchronization lock.
    /// </summary>
    public string LockFieldName { get; }

    /// <summary>
    /// Async state machines only: dispatch context marker used to reject nested completion waits.
    /// </summary>
    public string LockHeldFieldName { get; }

    public string LastTriggerFieldName { get; }

    public override bool IsEnabled { get; }

    public string[] TriggerNames { get; }

    public override bool AddFields()
    {
        if (_hasStates)
        {
            _document.WriteLine($"private {TriggerEnumTypeName} {LastTriggerFieldName} = {TriggerEnumTypeName}.{UndefinedTrigger};");
            if (_classCommonBuilder.IsAsync)
            {
                _document.WriteLineNoTabs();
                _document.WriteLine($"private readonly {CommonTypeNames.Object} {LockFieldName} = new();");
                _document.WriteLine($"private readonly {CommonTypeNames.Queue}<({TriggerEnumTypeName} Trigger, {CommonTypeNames.CancellationToken} Token, {CommonTypeNames.TaskCompletionSource}<{CommonTypeNames.Bool}>? Completion, {CommonTypeNames.Long}? Generation)> {LockFieldName}_Queue = new();");
                _document.WriteLine($"private {CommonTypeNames.Bool} {LockFieldName}_Processing;");
                _document.WriteLine($"private {CommonTypeNames.Bool} {LockFieldName}_Initializing;");
                _document.WriteLine($"private {CommonTypeNames.Long} {LockFieldName}_Generation;");
                _document.WriteLine($"private {CommonTypeNames.Exception}? {LockFieldName}_Failure;");
                _document.WriteLine($"private readonly {CommonTypeNames.TaskCompletionSource}<{CommonTypeNames.Bool}> {LockFieldName}_Fault = new({CommonTypeNames.TaskCreationOptions}.RunContinuationsAsynchronously);");
                _document.WriteLine("/// <summary>Faults on the first processing failure; remains pending while the machine is healthy.</summary>");
                _document.WriteLine($"public {CommonTypeNames.Task} StateMachineFailure => {LockFieldName}_Fault.Task;");
                _document.WriteLine($"private readonly {CommonTypeNames.AsyncLocal}<{CommonTypeNames.Bool}> {LockHeldFieldName} = new();");
            }

            return true;
        }

        return false;
    }


    public override bool AddPublicMethods()
    {
        return _hasTriggers && AddTriggerMethods();
    }

    private bool AddTriggerMethods()
    {
        var first = true;
        var triggersAdded = false;

        foreach (var trigger in _triggerMethodsProvider.Triggers)
        {
            var isAlsoState = _statesBuilder.StateExists(trigger.Name);

            if (!isAlsoState && trigger.IsPartial)
            {
                triggersAdded = true;
                first = _document.WriteSeparatorLine(first);

                var parameters = "";
                if (trigger.HasParameters)
                {
                    var parameterList = new List<string>();
                    foreach (var parameter in trigger.Parameters)
                    {
                        parameterList.Add($"{(string.IsNullOrWhiteSpace(parameter.Modifiers) ? "" : $"{parameter.Modifiers} ")}{parameter.ParameterType} {parameter.Name}");
                    }

                    parameters = string.Join(", ", parameterList);

                }

                var isAsync = _classCommonBuilder.IsAsync;
                var returnsCompletion = isAsync && _hasStates && trigger.IsTaskReturnType;
                var modifiers = isAsync && !returnsCompletion ? trigger.AsyncModifiers : trigger.Modifiers;
                _document.WriteLine($"{modifiers} {trigger.ReturnType} {trigger.Name}({parameters})");
                _document.WriteLineBlockOpen();
                if (_hasStates)
                {
                    if (!isAsync)
                    {
                        _classCommonBuilder.AddAssertIsInitialized();
                    }
                    if (returnsCompletion)
                    {
                        _document.WriteLine($"return {InvokeTriggerMethodName}({TriggerEnumTypeName}.{trigger.Name}, {trigger.CancellationTokenParameterName ?? "default"});");
                    }
                    else
                    {
                        AddInvokeTrigger($"{TriggerEnumTypeName}.{trigger.Name}", trigger.CancellationTokenParameterName ?? "default");
                    }
                }

                if (!isAsync && trigger.ReturnType != CommonTypeNames.Void)
                {
                    _document.WriteLine($"return default({trigger.ReturnType});");
                }

                _document.WriteLineBlockClose();
                if (isAsync && _hasStates && trigger.IsTaskReturnType && (!trigger.HasParameters || trigger.CancellationTokenParameterName is not null))
                {
                    var postParameters = trigger.HasParameters ? $"{parameters} = default" : parameters;
                    _document.WriteLineNoTabs();
                    _document.WriteLine("/// <summary>Enqueues the trigger without waiting for execution. Observe StateMachineFailure for processing errors.</summary>");
                    if (trigger.CancellationTokenParameterName is not null)
                    {
                        _document.WriteLine($"/// <param name=\"{trigger.CancellationTokenParameterName}\">Token for cooperative cancellation.</param>");
                    }
                    _document.WriteLine($"{trigger.Accessibility} {CommonTypeNames.Void} Post{trigger.Name}({postParameters})");
                    _document.WriteLineBlockOpen();
                    _document.WriteLine($"_ = {InvokeTriggerMethodName}({TriggerEnumTypeName}.{trigger.Name}, {trigger.CancellationTokenParameterName ?? "default"}, post: true);");
                    _document.WriteLineBlockClose();
                }
            }
        }

        return triggersAdded;
    }

    public void AddInvokeTrigger(string trigger, string cancellationToken = "default")
    {
        _document.WriteLine(_classCommonBuilder.IsAsync
            ? $"await {InvokeTriggerMethodName}({trigger}, {cancellationToken});"
            : $"{InvokeTriggerMethodName}({trigger});");
    }
}