using Twia.StateMachine.CodeGenerator.Declarations;

namespace Twia.StateMachine.CodeGenerator.Builders.Sync;

public class StatesManagementBuilder : BuilderBase
{
    private readonly CSharpDocumentWriter _document;
    private readonly StatesBuilder _statesBuilder;
    private readonly TriggerMethodsProvider _triggerMethodsProvider;
    private readonly TriggersBuilder _triggersBuilder;
    private readonly AfterTransitionsBuilder _afterTransitionsBuilder;
    private readonly ObservableBuilder _observableBuilder;
    private readonly ClassCommonBuilder _classCommonBuilder;

    private readonly string _isInitializedFieldName;
    private readonly bool _stateIsAccessible;


    public StatesManagementBuilder(CSharpDocumentWriter document, StateMachineDeclaration declaration,
        StatesBuilder statesBuilder, TriggerMethodsProvider triggerMethodsProvider, TriggersBuilder triggersBuilder,
        AfterTransitionsBuilder afterTransitionsBuilder, ObservableBuilder observableBuilder,
        ClassCommonBuilder classCommonBuilder)
    {
        _document = document;
        _statesBuilder = statesBuilder;
        _triggerMethodsProvider = triggerMethodsProvider;
        _triggersBuilder = triggersBuilder;
        _afterTransitionsBuilder = afterTransitionsBuilder;
        _observableBuilder = observableBuilder;
        _classCommonBuilder = classCommonBuilder;
        _stateIsAccessible = declaration.StateAccessible;

        _isInitializedFieldName = classCommonBuilder.ToPrivateName("IsInitialized");
    }


    public override bool IsEnabled => _statesBuilder.IsEnabled || _triggersBuilder.IsEnabled;

    public override bool AddFields()
    {
        var volatileModifier = _classCommonBuilder.IsAsync ? "volatile " : "";
        _document.WriteLine($"private {volatileModifier}{CommonTypeNames.Bool} {_isInitializedFieldName} = false;");
        return true;
    }

    public override bool AddPublicMethods()
    {
        AddInitializeMethod();
        return true;
    }

    private void AddInitializeMethod()
    {
        var isAsync = _classCommonBuilder.IsAsync;
        var initializeMethodName = isAsync ? "InitializeStateMachineAsync" : "InitializeStateMachine";
        _document.WriteLine("/// <summary>");
        _document.WriteLine("/// Initialize the state machine before it is used.");
        _document.WriteLine("/// </summary>");
        _document.WriteLine("/// <remarks>");
        _document.WriteLine("/// The state machine must be initialized once (and only once) before any of the other generated methods and properties can be used.");
        _document.WriteLine("/// </remarks>");
        if (isAsync)
        {
            _document.WriteLine("/// <param name=\"cancellationToken\">Token to cancel the initialization.</param>");
        }
        _document.WriteLine($"/// <exception cref=\"{CommonTypeNames.InvalidOperationException}\">");
        _document.WriteLine($"/// {initializeMethodName}() can only be called once in the life of a state machine");
        _document.WriteLine("/// </exception>");
        if (isAsync && _statesBuilder.HasStates)
        {
            _document.WriteLine($"public {CommonTypeNames.Task} {initializeMethodName}({CommonTypeNames.CancellationToken} cancellationToken = default)");
            _document.WriteLine($"    => {_triggersBuilder.InvokeTriggerMethodName}({_triggersBuilder.TriggerEnumTypeName}.{_triggersBuilder.UndefinedTrigger}, cancellationToken, initialize: true);");
            _document.WriteLineNoTabs();
            _document.WriteLine($"private async {CommonTypeNames.Task} {_triggersBuilder.LockFieldName}_InitializeCore({CommonTypeNames.CancellationToken} cancellationToken)");
        }
        else
        {
            _document.WriteLine(isAsync
                ? $"public async {CommonTypeNames.Task} {initializeMethodName}({CommonTypeNames.CancellationToken} cancellationToken = default)"
                : $"public {CommonTypeNames.Void} {initializeMethodName}()");
        }
        _document.WriteLineBlockOpen();
        _document.WriteLine($"if ({_isInitializedFieldName})");
        _document.WriteLineBlockOpen();
        _document.WriteLine($$"""throw new {{CommonTypeNames.InvalidOperationException}}("'{{initializeMethodName}}()' can only be called once in the lifecycle of a state machine instance.");""");
        _document.WriteLineBlockClose();
        if (_statesBuilder.HasInitialState)
        {
            var initialStateName = _statesBuilder.InitialStateName;
            _document.WriteLineNoTabs();
            _document.WriteLine($"// Move to initial state '{initialStateName}'.");
            _document.WriteLine(_statesBuilder.EnterStateStatement(initialStateName!, "\"Initial\"", "cancellationToken"));
        }

        if (!_statesBuilder.HasStates)
        {
            _observableBuilder.InvokeOnStateChanged("null", _statesBuilder.UndefinedStateName, "\"Initial\"", addLine: true);
        }

        _document.WriteLineNoTabs();
        if (isAsync && _statesBuilder.HasStates)
        {
            _document.WriteLine($"lock ({_triggersBuilder.LockFieldName}) {{ {_isInitializedFieldName} = true; }}");
        }
        else
        {
            _document.WriteLine($"{_isInitializedFieldName} = true;");
        }
        _document.WriteLineBlockClose();

    }

    public override bool AddPrivateMethods()
    {
        AddAssertIsInitialized();
        if (_statesBuilder.HasStates)
        {
            _document.WriteLineNoTabs();
            AddInvokeTriggerMethod();
            _document.WriteLineNoTabs();
            AddEnterStateMethod();
            _document.WriteLineNoTabs();
            return AddStateMethods();
        }

        return true;
    }

    private void AddEnterStateMethod()
    {
        const string stateParameterName = "state";
        const string reasonParameterName = "reason";
        const string cancellationTokenName = "cancellationToken";
        if (_classCommonBuilder.IsAsync)
        {
            _document.WriteLine($"private async {CommonTypeNames.Task} {_statesBuilder.EnterStateMethodName}({_statesBuilder.StateFullTypeName} {stateParameterName}, {CommonTypeNames.String} {reasonParameterName}, {CommonTypeNames.CancellationToken} {cancellationTokenName})");
        }
        else
        {
            _document.WriteLine($"private {CommonTypeNames.Void} {_statesBuilder.EnterStateMethodName}({_statesBuilder.StateFullTypeName} {stateParameterName}, {CommonTypeNames.String} {reasonParameterName})");
        }
        _document.WriteLineBlockOpen();
        _afterTransitionsBuilder.AddClearTimers();
        _observableBuilder.AddObserveStateChange(stateParameterName, reasonParameterName);
        _document.WriteLine($"{_statesBuilder.StateFieldName} = {stateParameterName};");
        if (_classCommonBuilder.IsAsync)
        {
            _document.WriteLine($"lock ({_triggersBuilder.LockFieldName}) {{ {_triggersBuilder.LockFieldName}_Generation++; }}");
            _document.WriteLine($"await {_triggersBuilder.DispatchTriggerMethodName}({_triggersBuilder.TriggerEnumTypeName}.{_triggersBuilder.EntryTriggerName}, {cancellationTokenName}).ConfigureAwait(false);");
        }
        else
        {
            _triggersBuilder.AddInvokeTrigger($"{_triggersBuilder.TriggerEnumTypeName}.{_triggersBuilder.EntryTriggerName}", cancellationTokenName);
        }
        _document.WriteLineBlockClose();
    }

    private void AddInvokeTriggerMethod()
    {
        if (_classCommonBuilder.IsAsync)
        {
            AddAsyncQueuedInvokeTriggerMethod();
            _document.WriteLineNoTabs();
            _document.WriteLine($"private async {CommonTypeNames.Task} {_triggersBuilder.DispatchTriggerMethodName}({_triggersBuilder.TriggerEnumTypeName} trigger, {CommonTypeNames.CancellationToken} cancellationToken)");
        }
        else
        {
            _document.WriteLine($"private {CommonTypeNames.Void} {_triggersBuilder.InvokeTriggerMethodName}({_triggersBuilder.TriggerEnumTypeName} trigger)");
        }
        _document.WriteLineBlockOpen();
        _document.WriteLine($"{_triggersBuilder.LastTriggerFieldName} = trigger;");
        if (_statesBuilder.HasStates)
        {
            _document.WriteLineNoTabs();
            _document.WriteLine($"switch ({_statesBuilder.StateFieldName})");
            _document.WriteLineBlockOpen();
            var first = true;
            foreach (var stateName in _statesBuilder.StateNames)
            {
                first = _document.WriteSeparatorLine(first);
                _document.WriteLine($"case {_statesBuilder.StateFullTypeName}.{stateName}:");
                _document.Indent++;
                var state = _statesBuilder.GetState(stateName);
                if (_classCommonBuilder.IsAsync)
                {
                    if (state.IsTaskReturnType && (!state.HasParameters || state.CancellationTokenParameterName is not null))
                    {
                        var argument = state.HasParameters ? "cancellationToken" : "";
                        _document.WriteLine($"await {stateName}({argument});");
                        _document.WriteLine("break;");
                    }
                    else
                    {
                        _document.WriteLine($"throw new {CommonTypeNames.InvalidOperationException}(\"The state '{stateName}' is not usable because it does not have the right signature.\");");
                    }
                }
                else if (state is { ReturnType: CommonTypeNames.Void, HasParameters: false })
                {
                    _document.WriteLine($"{stateName}();");
                    _document.WriteLine("break;");
                }
                else
                {
                    _document.WriteLine($"throw new {CommonTypeNames.InvalidOperationException}(\"The state '{stateName}' is not usable because it does not have the right signature.\");");
                }
                _document.Indent--;
            }

            _document.WriteLineBlockClose();
        }

        _document.WriteLineBlockClose();
    }

    private void AddAsyncQueuedInvokeTriggerMethod()
    {
        var gate = _triggersBuilder.LockFieldName;
        var context = _triggersBuilder.LockHeldFieldName;
        var clearTimers = _afterTransitionsBuilder.IsEnabled ? $"{gate}_ClearTimers();" : "";
        var code = $$"""
            private {{CommonTypeNames.Task}} {{_triggersBuilder.InvokeTriggerMethodName}}({{_triggersBuilder.TriggerEnumTypeName}} trigger, {{CommonTypeNames.CancellationToken}} cancellationToken, {{CommonTypeNames.Bool}} initialize = false, {{CommonTypeNames.Bool}} post = false, {{CommonTypeNames.Long}}? generation = null)
            {
                if (!post && {{context}}.Value)
                {
                    throw new {{CommonTypeNames.InvalidOperationException}}("Cannot await a trigger from this machine's action or condition. Use the generated Post trigger method instead.");
                }
                // Posted (fire-and-forget) triggers have no caller waiting, so no completion is allocated for them.
                var completion = post ? null : new {{CommonTypeNames.TaskCompletionSource}}<{{CommonTypeNames.Bool}}>({{CommonTypeNames.TaskCreationOptions}}.RunContinuationsAsynchronously);
                {{CommonTypeNames.Bool}} start;
                lock ({{gate}})
                {
                    if ({{gate}}_Failure is not null)
                    {
                        throw new {{CommonTypeNames.InvalidOperationException}}("The state machine has faulted.", {{gate}}_Failure);
                    }
                    if (initialize)
                    {
                        if ({{gate}}_Initializing || {{_isInitializedFieldName}})
                        {
                            throw new {{CommonTypeNames.InvalidOperationException}}("The state machine can only be initialized once.");
                        }
                        cancellationToken.ThrowIfCancellationRequested();
                        {{gate}}_Initializing = true;
                    }
                    else if (!{{_isInitializedFieldName}} && !(post && ({{context}}.Value || (generation.HasValue && {{gate}}_Initializing))))
                    {
                        throw new {{CommonTypeNames.InvalidOperationException}}("The state machine is not initialized yet.");
                    }
                    {{gate}}_Queue.Enqueue((trigger, cancellationToken, completion, generation));
                    start = !{{gate}}_Processing;
                    {{gate}}_Processing = true;
                }
                if (start)
                {
                    _ = {{CommonTypeNames.Task}}.Run({{gate}}_DrainAsync);
                }
                return post ? {{CommonTypeNames.Task}}.CompletedTask : completion!.Task;
            }

            private async {{CommonTypeNames.Task}} {{gate}}_DrainAsync()
            {
                while (true)
                {
                    ({{_triggersBuilder.TriggerEnumTypeName}} Trigger, {{CommonTypeNames.CancellationToken}} Token, {{CommonTypeNames.TaskCompletionSource}}<{{CommonTypeNames.Bool}}>? Completion, {{CommonTypeNames.Long}}? Generation) request;
                    lock ({{gate}})
                    {
                        if ({{gate}}_Queue.Count == 0)
                        {
                            {{gate}}_Processing = false;
                            return;
                        }
                        request = {{gate}}_Queue.Dequeue();
                    }
                    if (request.Token.IsCancellationRequested)
                    {
                        if (request.Trigger == {{_triggersBuilder.TriggerEnumTypeName}}.{{_triggersBuilder.UndefinedTrigger}})
                        {
                            lock ({{gate}}) { {{gate}}_Initializing = false; }
                        }
                        request.Completion?.TrySetCanceled(request.Token);
                        continue;
                    }
                    if (request.Generation.HasValue && request.Generation.Value != {{gate}}_Generation)
                    {
                        request.Completion?.TrySetResult(true);
                        continue;
                    }
                    {{context}}.Value = true;
                    try
                    {
                        if (request.Trigger == {{_triggersBuilder.TriggerEnumTypeName}}.{{_triggersBuilder.UndefinedTrigger}})
                        {
                            await {{gate}}_InitializeCore(request.Token).ConfigureAwait(false);
                        }
                        else
                        {
                            await {{_triggersBuilder.DispatchTriggerMethodName}}(request.Trigger, request.Token).ConfigureAwait(false);
                        }
                        request.Completion?.TrySetResult(true);
                    }
                    catch ({{CommonTypeNames.Exception}} error)
                    {
                        lock ({{gate}}) { {{gate}}_Failure = error; }
                        {{clearTimers}}
                        if (error is {{CommonTypeNames.OperationCanceledException}} && request.Token.IsCancellationRequested)
                        {
                            request.Completion?.TrySetCanceled(request.Token);
                        }
                        else
                        {
                            request.Completion?.TrySetException(error);
                            _ = request.Completion?.Task.Exception;
                        }
                        lock ({{gate}})
                        {
                            {{gate}}_Failure = error;
                            while ({{gate}}_Queue.Count > 0)
                            {
                                var pending = {{gate}}_Queue.Dequeue().Completion;
                                pending?.TrySetException(error);
                                _ = pending?.Task.Exception;
                            }
                            {{gate}}_Processing = false;
                        }
                        {{gate}}_Fault.TrySetException(error);
                        return;
                    }
                    finally
                    {
                        {{context}}.Value = false;
                    }
                }
            }
            """;
        foreach (var line in code.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                _document.WriteLineNoTabs();
            }
            else
            {
                _document.WriteLine(line.TrimEnd('\r'));
            }
        }
        if (_afterTransitionsBuilder.IsEnabled)
        {
            _document.WriteLineNoTabs();
            _document.WriteLine($"private {CommonTypeNames.Void} {gate}_ClearTimers()");
            _document.WriteLineBlockOpen();
            _afterTransitionsBuilder.AddClearTimers();
            _document.WriteLineBlockClose();
        }
    }

    private void AddAssertIsInitialized()
    {
        var initializeMethodName = _classCommonBuilder.IsAsync ? "InitializeStateMachineAsync" : "InitializeStateMachine";
        _document.WriteLine($"private {CommonTypeNames.Void} {_classCommonBuilder.AssertIsInitializedMethodName}()");
        _document.WriteLineBlockOpen();
        _document.WriteLine($"if (!{_isInitializedFieldName})");
        _document.WriteLineBlockOpen();
        _document.WriteLine($"""throw new {CommonTypeNames.InvalidOperationException}("The state machine is not initialized yet. Call '{initializeMethodName}()' on the {_classCommonBuilder.StateMachineName} instance before using it.");""");
        _document.WriteLineBlockClose();
        _document.WriteLineBlockClose();
    }


    private bool AddStateMethods()
    {
        var firstStateMethod = true;
        var methodsAdded = false;

        foreach (var stateName in _statesBuilder.StateNames)
        {
            var state = _statesBuilder.GetState(stateName);
            if (state.IsPartial)
            {
                methodsAdded = true;
                var onEntryTransitions = state.Transitions
                    .Where(transition => transition.TransitionType == TransitionType.OnEntry).ToList();
                var hasEntryTransitions = onEntryTransitions.Count > 0;

                var onExitTransitions = state.Transitions
                    .Where(transition => transition.TransitionType == TransitionType.OnExit).ToList();
                var hasExitTransactions = onExitTransitions.Count > 0;

                var triggerTransitions = state.Transitions
                    .Where(transition => transition.TransitionType is TransitionType.OnTrigger or TransitionType.Internal)
                    .Where(transition => _triggerMethodsProvider.TriggerExists(transition.Trigger))
                    .ToList();
                var hasTriggerTransactions = triggerTransitions.Count > 0;

                var triggerlessTransitions = state.Transitions
                    .Where(transition => transition.TransitionType == TransitionType.Triggerless).ToList();
                var hasTriggerlessTransitions = triggerlessTransitions.Count > 0;

                var hasAfterTransitions = _afterTransitionsBuilder.HasAfterTransitions(stateName);

                firstStateMethod = _document.WriteSeparatorLine(firstStateMethod);
                var parameters = "";
                if (state.HasParameters)
                {
                    var parameterList = new List<string>();
                    foreach (var parameter in state.Parameters)
                    {
                        parameterList.Add($"{(string.IsNullOrWhiteSpace(parameter.Modifiers) ? "" : $"{parameter.Modifiers} ")}{parameter.ParameterType} {parameter.Name}");
                    }

                    parameters = string.Join(", ", parameterList);

                }
                var isAsync = _classCommonBuilder.IsAsync;
                var cancellationToken = state.CancellationTokenParameterName ?? "default";
                _document.WriteLine($"{(isAsync ? state.AsyncModifiers : state.Modifiers)} {state.ReturnType} {state.Name}({parameters})");
                _document.WriteLineBlockOpen();

                var onExitCall = hasExitTransactions ? $"{(isAsync ? "await " : "")}OnExit{state.Name}();" : null;

                if (hasExitTransactions)
                {
                    _document.WriteLine(isAsync
                        ? $"async {CommonTypeNames.Task} OnExit{state.Name}()"
                        : $"{CommonTypeNames.Void} OnExit{state.Name}()");
                    _document.WriteLineBlockOpen();
                    foreach (var transitionDeclaration in onExitTransitions)
                    {
                        _document.WriteConditionAndAction(transitionDeclaration);
                    }

                    _document.WriteLineBlockClose();
                    _document.WriteLineNoTabs();
                }

                if (hasEntryTransitions || hasTriggerTransactions || hasAfterTransitions || hasTriggerlessTransitions)
                {
                    _document.WriteLine($"switch ({_triggersBuilder.LastTriggerFieldName})");
                    _document.WriteLineBlockOpen();
                    var first = true;

                    if (hasEntryTransitions || hasAfterTransitions || hasTriggerlessTransitions)
                    {
                        first = _document.WriteSeparatorLine(first);

                        _document.WriteLine(
                            $"case {_triggersBuilder.TriggerEnumTypeName}.{_triggersBuilder.EntryTriggerName}:");
                        _document.Indent++;

                        _afterTransitionsBuilder.AddStartTimers(stateName);
                        foreach (var transitionDeclaration in onEntryTransitions)
                        {
                            _document.WriteConditionAndAction(transitionDeclaration);
                        }

                        if (hasTriggerlessTransitions)
                        {
                            foreach (var transition in triggerlessTransitions.Where(transition => _statesBuilder.StateExists(transition.TargetState)))
                            {
                                _document.WriteConditionActionAndTransition(transition, onExitCall,
                                    (document, declaration) =>
                                    {
                                        document.WriteLine(_statesBuilder.EnterStateStatement(
                                            declaration.TargetState, "\"Triggerless\"", cancellationToken));
                                    }
                                );
                            }
                        }

                        _document.WriteLine("break;");
                        _document.Indent--;
                    }

                    if (hasTriggerTransactions)
                    {
                        var triggersGrouped = triggerTransitions
                                .GroupBy(trigger => trigger.Trigger);
                        foreach (var trigger in triggersGrouped)
                        {
                            first = _document.WriteSeparatorLine(first);
                            _document.WriteLine($"case {_triggersBuilder.TriggerEnumTypeName}.{trigger.Key}:");
                            _document.Indent++;
                            foreach (var transition in trigger.ToList())
                            {
                                switch (transition.TransitionType)
                                {
                                    case TransitionType.OnTrigger:
                                        if (_statesBuilder.StateExists(transition.TargetState))
                                        {
                                            _document.WriteConditionActionAndTransition(transition, onExitCall,
                                                (document, declaration) =>
                                                {
                                                    document.WriteLine(_statesBuilder.EnterStateStatement(
                                                        declaration.TargetState, $"\"Trigger: {trigger.Key}\"", cancellationToken));
                                                }
                                            );
                                        }

                                        break;

                                    case TransitionType.Internal:
                                        _document.WriteConditionAndAction(transition);
                                        break;

                                    default:
                                        throw new InvalidOperationException(
                                            $"Unexpected transition type: {transition.TransitionType}");
                                }
                            }

                            _document.WriteLine("break;");
                            _document.Indent--;
                        }
                    }

                    if (hasAfterTransitions)
                    {
                        _afterTransitionsBuilder.AddTimerTransitions(stateName, first, onExitCall, cancellationToken);
                    }

                    _document.WriteLineBlockClose();
                }

                if (!isAsync && state.ReturnType != CommonTypeNames.Void)
                {
                    _document.WriteLine($"return default({state.ReturnType});");
                }

                _document.WriteLineBlockClose();
            }
        }

        return methodsAdded;
    }

    /// <inheritdoc />
    public override bool AddPublicProperties()
    {
        if (!_stateIsAccessible)
        {
            return false;
        }

        _document.WriteLine("/// <summary>");
        _document.WriteLine("/// Readonly property to get the current state the state machine is in.");
        _document.WriteLine("/// </summary>");
        _document.WriteLine("/// <value>");
        _document.WriteLine("/// The current state of the state machine.");
        _document.WriteLine("/// </value>");
        _document.WriteLine($"/// <exception cref=\"{CommonTypeNames.InvalidOperationException}\">");
        _document.WriteLine("/// the state is not initialized yet");
        _document.WriteLine("/// </exception>");
        _document.WriteLine("public State CurrentState");
        _document.WriteLineBlockOpen();
        _document.WriteLine("get");
        _document.WriteLineBlockOpen();
        _document.WriteLine($"{_classCommonBuilder.AssertIsInitializedMethodName}();");
        _document.WriteLineNoTabs();
        _document.WriteLine($"return {_statesBuilder.StateFieldName};");
        _document.WriteLineBlockClose();
        _document.WriteLineBlockClose();

        return true;
    }
}
