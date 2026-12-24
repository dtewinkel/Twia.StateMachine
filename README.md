# Twia.StateMachine

A generator of simple state machines, defined by attributes and conventions, for C# applications.

## Getting started

1. Install the [Twia.StateMachine](https://www.nuget.org/packages/Twia.StateMachine) package from [NuGet](https://www.nuget.org/).
2. Create a state machine class with triggers, states and transitions. 
   - See [Overview](#overview) for a quick but insightful overview.
   - See [Attributes](#attributes) for a detailed description of the attributes that can be used to define the state machine.
3. Use the state machine.

## Overview

Generates state machines based on attributes applied to a class and methods of that class.

The following UML state machine diagram:

![Simple state machine](https://raw.githubusercontent.com/dtewinkel/Twia.StateMachine/refs/heads/main/documentation/media/generated/StateMachine.png)

Can be defined in code as:

```csharp
[StateMachine]
public partial class MyStateMachine
{
    private readonly IEngine _engine;

    public MyStateMachine(IEngine engine)
    {
        _engine = engine;
    }

    [InitialState]
    [Transition(nameof(Run), nameof(Running))]
    private partial void Stopped();

    [State]
    [OnEntry("_engine.Run()")]
    [OnExit("_engine.Stop()")]
    [Transition(nameof(Stop), nameof(Stopped))]
    [TransitionAfter("1:00:00", nameof(Stopped))]
    private partial void Running();

    [Trigger]
    public partial void Run();

    [Trigger]
    public partial void Stop();
}
```

The state machine will start in de Stopped state.

When the `Run` method is called, it will transition to the `Running` state, executing the `_engine.Run()` method on entry.

After one hour in the `Running` state, it will automatically transition back to the `Stopped` state, executing the `_engine.Stop()` method on entry if the engine is running.

When the `Stop` method is called, it will transition to the `Stopped` state, executing the `_engine.Stop()` method on entry if the engine is running.

To use the above state machine:

```csharp
var engine = new StrongEngine();
var stateMachine = new MyStateMachine(engine);
stateMachine.InitializeStateMachine(); // Initialize the state machine. Brings it to the initial state.

stateMachine.Run(); // Transitions to Running state.
stateMachine.Stop(); // Transitions to Stopped state.

...

if(stateMachine.CurrentState == MyStateMachine.State.Running)
{
    stateMachine.Stop();
}
```

## Attributes

A number of attributes are available to define the state machine.

### The state machine class

The state machine class must be marked with the `StateMachineAttribute` attribute.

The class must be declared as `partial` to allow the code generator to generate the implementation.

```csharp
[StateMachine]
public partial class MyStateMachine
{
}
```

A state machine class can be embedded in another class.

The state machine attribute has two optional parameters:

- `StateAccessible`: defautls to `true`. Set to `false` to not add the `IStateAccess<TState>` interface to the state machine class, and thus not generate the `CurrentState` property.
- `Observable`: defaults to `false`. Set to `true` to add the `IStateMachineEvents<TState>` interface to the state machine class, and thus generate the `StateChanged` event.

If both parameters are set to `false`, the state machine will not generate the `State` enum as a public type.

```csharp
[StateMachine(Observable = false, StateAccessible = false)]
public partial class MyStateMachine
{
}
```

### Triggers

Triggers may initiate a transition from one state to another.

A trigger is represented by a method. This method must be marked with the `TriggerAttribute` attribute.

To send the trigger the method must be invoked.

These methods must:

- be declared as `partial`
- have no implementation
- have a `void` return type
- have no parameters

```csharp
[StateMachine]
public partial class MyStateMachine
{
    [Trigger]
    public partial void Run();
}
```

### States

Methods that represent states must be marked with the `StateAttribute` attribute.

These methods must:

- be declared as `partial`
- and have no implementation
- preferably be private, as they should not be called by users of the state machine

```csharp
[StateMachine]
public partial class MyStateMachine
{
    [State]
    private partial void Running();
}
```

Exactly one of the states must be marked with the `InitialStateAttribute` attribute to indicate the starting state of the state machine. The method must follow the same rules as methods marked with the `StateAttribute`.

```csharp
[StateMachine]
public partial class MyStateMachine
{
    [InitialState]
    private partial void Stopped();
}
```

### Transitions

Transition brings the state machine from one state to another, or trigger actions internal in the state. 

#### Normal transitions

A normal transition is defined by the `Transition` attribute.

A transition is triggered by a given trigger and will bring the state machine to the target state.

A transition may have a guard condition that must evaluate to true for the transition to activate.

A transition may have an action that is executed when the transition executes.

Transitions are defined on the state the transition originates from, the source state. The target state of a transition may be another state, or it may transition back to the source state.

```csharp
[StateMachine]
public partial class MyStateMachine
{
    [State]
    [Transition(nameof(Stop), nameof(Stopped))]
    private partial void Running();
}
```

The example shows that, when in state `Running`, on reception of the trigger `Stop` the state should transition to the state `Stopped`.

#### Triggerless transitions

A transition may be triggerless. In that case the `TriggerlessTransition` attribute must be used.

A transition is not triggered, but executes once the state is entered and will bring the state machine to the target state.

A transition may have a guard condition that must evaluate to true for the transition to activate.

A transition may have an action that is executed when the transition executes.

```csharp
[StateMachine]
public partial class MyStateMachine
{
    [State]
    [TriggerlessTransition(nameof(Stopped))]
    [OnEntry("_engine.Stop()")]
    private partial void Stopping();
}
```

The example shows that, when in state `Stopping`, on completion of the entry action, the state should transition to the state `Stopped`.

:warning: The `Transition` and `TriggerlessTransition` attributes can only be used on methods that also have the `State` or `InitialState` attribute.

#### Guard conditions

`Condition` and `Action` snippets are compiled in the generated state-machine class, so they can reference its members, including private members. The generator uses `#line` directives to map compiler diagnostics for these snippets to the source line of the corresponding attribute argument, then restores the generated-file mapping. For multiline snippets, subsequent lines advance from that starting line; diagnostic columns refer to the generated code, not character positions inside the attribute string.

```csharp
[StateMachine]
public partial class MyStateMachine
{
    [State]
    [Transition(nameof(Stop), nameof(Stopped), Condition = "_engine.Speed > 1000")]
    private partial void Running();
}
```

The example shows that, when in state `Running`, on reception of the trigger `Stop`, and when the condition `_engine.Speed > 1000` is true, then the state should transition to the state `Stopped`.

#### Action on transition

```csharp
[StateMachine]
public partial class MyStateMachine
{
    [State]
    [Transition(nameof(Stop), nameof(Stopped), Action = "_engine.Stop()")]
    private partial void Running();
}
```

The example shows that, when in state `Running`, on reception of the trigger `Stop`, the action `_engine.Stop()` will be executed, and the state will transition to the state `Stopped`.

### Entry and Exit actions

Actions can be define that should be executed on entry of a state, or on exit of a state.

```csharp
[StateMachine]
public partial class MyStateMachine
{
    [InitialState]
    [Transition(nameof(Run), nameof(Running))]
    private partial void Stopped();

    [State]
    [OnEntry("_engine.Run()")]
    [OnExit("_engine.Stop()")]
    [Transition(nameof(Stop), nameof(Stopped))]
    [TransitionAfter("1:00:00", nameof(Stopped))]
    private partial void Running();
 }
```

Entry and Exit actions cal also define a guard condition.

### Internal Transitions

Internal transitions have a trigger, and an actions and can have a guard condition.

Internal after transitions have a delay, an action and can have a guard condition and a initial delay.
Internal after every transitions have an interval, an action and can have a guard condition and a initial delay.

Do activities are started once the state is entered and all `OnEntry` actions have completed. They run in a background task until they finish or the state is exited.

```csharp
[StateMachine]
public partial class MyStateMachine
{
    [InitialState]
    [Transition(nameof(Run), nameof(Running))]
    private partial void Stopped();

    [State]
    [OnEntry("_engine.Run()")]
    [OnExit("_engine.Stop()")]
    [Transition(nameof(Stop), nameof(Stopped))]
    [Internal(nameof(Run), "_engine.Run()")]
    [InternalAfter("0:00:55", "_engine.StartCooling()")]
    [InternalAfterEvery("0:00:05", "_engine.CheckTemperature()", InitialDelay = "PT1H")]
    [TransitionAfter("1:00:00", nameof(Stopped))]
    private partial void Running();
 }
```

Period values used by `TransitionAfter`, `InternalAfter`, `InternalAfterEvery`, and their `InitialDelay` settings must be greater than zero and less than 32 days. Values may use invariant `TimeSpan` format (for example, `"0:00:05"`) or XML duration format (for example, `"PT5S"`). Zero, negative values, values of 32 days or more, and unparseable strings are invalid.

Because internal transitions do not leave the state, their `OnExit` and `OnEntry` actions will not be executed.

## Async state machines

Mark the class with `[AsyncStateMachine]` instead of `[StateMachine]`. It has the same properties. Note that `System.Runtime.CompilerServices.AsyncStateMachineAttribute` has the same name; use the `Twia.StateMachine` namespace explicitly if both are in scope.

- Trigger and state methods must be `partial` and return `Task` (`ValueTask` is not supported, SMG0014; other return types give SMG0013). They may have no parameters or a single `CancellationToken` (SMG0015).
- Conditions and actions may be sync or async. Expressions returning an awaitable (`Task`, `ValueTask`, the result of `ConfigureAwait`, ...) are awaited, and expressions containing `await` are supported. A null-conditional expression such as `_service?.SaveAsync()` is awaited when it is not null; when it is null, an action does nothing and a condition is false. To start work in an action without waiting for it, assign the result: `_ = SaveAsync()` or `_task = SaveAsync()`. This is also allowed in a `[StateMachine]`; exceptions of such work are not observed by the state machine. In an action with multiple statements, write `await` for each asynchronous call yourself; a missing one gives warning SMG0017. Using async snippets in a `[StateMachine]` gives SMG0016.
- Call `await InitializeStateMachineAsync()` before use.
- Trigger invocations are queued in FIFO enqueue order and processed by one worker per instance. Each returned `Task` completes when that trigger's processing finishes, including entry/exit actions; later triggers do not delay its completion. Processing runs on the thread pool, not the caller's synchronization context.
- For each trigger `Go(...)`, a non-waiting `PostGo(...)` method is generated with the same accessibility as the trigger. Use posting inside actions, conditions, and event handlers. Awaiting a trigger from the machine's dispatch context is rejected because it would deadlock. Posting returns after enqueueing, not after execution.
- Initialization uses the same queue. Public triggers are rejected until initialization completes. Entry/exit actions and triggerless transitions remain part of the current request. Obsolete timer requests are ignored after the originating state has been left.
- Cancellation before dispatch skips that request. Cancellation during dispatch is cooperative; processing must finish before another request starts. A processing exception or cancellation during execution faults the machine, fails pending requests, and rejects new requests because partial action effects cannot safely be rolled back.
- Observe the generated `StateMachineFailure` task to receive the first processing failure, including failures of posted and timer triggers. This task remains pending while the machine is healthy. Queueing is unbounded; producers must avoid generating triggers faster than they can be processed. Concurrent state reads are not a transactional snapshot of the queue.

## Generated methods, types, and properties

In addition to the states and trigger, the following public methods, types and properties are generated for each state machine class:

- Method `void InitializeStateMachine()`. Initializes the state machine and brings it to the initial state.
- Enum `State`, embedded in the state machine class. Contains all states of the state machine as enum members.
  Enum `State` is only generated as a public type if at least one of the `StateAccessible` and `Observable` parameters of the `StateMachineAttribute` is `true`.
- Read-only property `State CurrentState { get; }`. Returns the current state of the state machine.
  Property `CurrentState` is only generated if the `StateAccessible` parameter of the `StateMachineAttribute` is `true`.
- Event `event EventHandler<StateChangedEventArgs<TState>>? OnStateChanged;`. Event to be notified about state changes. 
  Event `OnStateChanged` is only generated if the `Observable` parameter of the `StateMachineAttribute` is `true`.
