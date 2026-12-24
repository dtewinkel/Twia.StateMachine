using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Twia.StateMachine.CodeGenerator;

public static class StateMachineGeneratorDiagnostics
{
    private static readonly DiagnosticDescriptor _classMustBePartialDescriptor = new(
        "SMG0001", 
        "Class must be partial", 
        "The class '{0}' must be a partial type", 
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "To be able to generate the state machine logic, the class must be partial.");

    private static readonly DiagnosticDescriptor _multipleInitialStatesDescriptor = new(
        "SMG0002",
        "Only one InitialState allowed",
        "The method '{0}' is marked as InitialState, but method '{1}' is also marked as InitialState",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "Only one state can be marked with an InitialStateAttribute.");

    private static readonly DiagnosticDescriptor _noInitialStateDescriptor = new(
        "SMG0003",
        "An InitialState must be defined",
        "The class '{0}' must have one state that is marked as InitialState",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "A single state method must be marked with an InitialStateAttribute.");

    private static readonly DiagnosticDescriptor _methodCannotBeTriggerAndStateDescriptor = new(
        "SMG0004",
        "A state method cannot be a trigger the same time",
        "The state method '{0}' can not be a trigger at the same time",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "A state method (with the StateAttribute or InitialStateAttribute) can not be a trigger (with the TriggerAttribute).");

    private static readonly DiagnosticDescriptor _methodMustBeAStateDescriptor = new(
        "SMG0005",
        "Method must be declared as a state",
        "The method '{0}' must be declared as a state to be able to use any of the transition or initial state attributes",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "When any of the transition attributes (e.g. OnEntryAttribute, OnExitAttribute, TransitionAttribute, or TransitionAfterAttribute), " +
            "then that method must be marker with the StateAttribute.");

    private static readonly DiagnosticDescriptor _triggerCannotHaveStateAttributesDescriptor = new(
        "SMG0006",
        "Trigger can not have transition attributes",
        "The method '{0}' is declared as a trigger and cannot use any of the transitions",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "A method marked as a trigger with the TriggerAttribute cannot have any of the transition attributes (e.g. OnEntryAttribute, OnExitAttribute, TransitionAttribute, or TransitionAfterAttribute) applied.");

    private static readonly DiagnosticDescriptor _methodMustBePartialDescriptor = new(
        "SMG0007",
        "Method must be partial",
        "The method '{0}' must be a partial method",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "To be able to generate the state machine logic, the method must be partial.");

    private static readonly DiagnosticDescriptor _methodMustHaveVoidReturnTypeDescriptor = new(
        "SMG0008",
        "Method must have void return",
        "The method '{0}' must have a void return type",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "The generated method will not return anything and therefor must have a void return type.");

    private static readonly DiagnosticDescriptor _methodMustHaveNoParametersDescriptor = new(
        "SMG0009",
        "Method must have no parameters",
        "The method '{0}' must have no parameters",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "The generated method will use any parameters and therefor should not provide any.");

    private static readonly DiagnosticDescriptor _triggerMustBeDefinedDescriptor = new(
        "SMG0010",
        "Trigger must be defined",
        "The trigger '{0}' used for state method '{1}' must be defined",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "All triggers mentioned in Transitions must be defined as a trigger method.");

    private static readonly DiagnosticDescriptor _stateMustBeDefinedDescriptor = new(
        "SMG0011",
        "State must be defined",
        "The target State '{0}' used for the transition in state method '{1}' must be defined",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "All stated mentioned in Transitions must be defined as a state method.");

    private static readonly DiagnosticDescriptor _timeSpanMustBeValidDescriptor = new(
        "SMG0012",
        "TimeSpan value must be valid",
        "The time span '{0}' used for state method '{1}' must be be a valid TimeSpan parsable value and within the range of > 0 days and < 32 days",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "All time-span values must be valid.");

    private static readonly DiagnosticDescriptor _methodMustReturnTaskDescriptor = new(
        "SMG0013",
        "Method must return Task",
        "The method '{0}' must have a Task return type in an asynchronous state machine",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "State and trigger methods of a class marked with AsyncStateMachineAttribute must return System.Threading.Tasks.Task.");

    private static readonly DiagnosticDescriptor _valueTaskNotSupportedDescriptor = new(
        "SMG0014",
        "ValueTask is not supported",
        "The method '{0}' returns a ValueTask, which is not supported; use Task instead",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "State and trigger methods of an asynchronous state machine must return System.Threading.Tasks.Task. ValueTask is not supported.");

    private static readonly DiagnosticDescriptor _methodMustHaveNoParametersOrCancellationTokenDescriptor = new(
        "SMG0015",
        "Method must have no parameters or a single CancellationToken",
        "The method '{0}' must have no parameters, or a single CancellationToken parameter",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "The generated method will use any parameters and therefor should not provide any, except for one optional CancellationToken.");

    private static readonly DiagnosticDescriptor _asyncSnippetInSyncStateMachineDescriptor = new(
        "SMG0016",
        "Asynchronous action or condition requires an asynchronous state machine",
        "The state '{0}' has an asynchronous action or condition, which requires AsyncStateMachineAttribute instead of StateMachineAttribute",
        "Generator",
        DiagnosticSeverity.Error,
        true,
        "Actions and conditions that return a task or contain an await can only be used in a state machine marked with AsyncStateMachineAttribute.");

    private static readonly DiagnosticDescriptor _asyncCallIsNotAwaitedDescriptor = new(
        "SMG0017",
        "Asynchronous call in action is not awaited",
        "An action of the state '{0}' does not await '{1}'; add 'await', or assign the result to a discard ('_ = ...') when this is intended",
        "Generator",
        DiagnosticSeverity.Warning,
        true,
        "Only an action that is a single expression is awaited automatically. In an action with multiple statements each asynchronous call must be awaited explicitly.");

    public static Diagnostic ClassMustBePartialDiagnostics(ClassDeclarationSyntax declaration)
    {
        return Diagnostic.Create(_classMustBePartialDescriptor, declaration.Identifier.GetLocation(), declaration.Identifier.ToString());
    }

    public static Diagnostic MultipleInitialStatesDiagnostics(MethodDeclarationSyntax initialStateNode, string declarationName)
    {
        return Diagnostic.Create(_multipleInitialStatesDescriptor, initialStateNode.Identifier.GetLocation(), initialStateNode.Identifier.ToString(), declarationName);
    }

    public static Diagnostic NoInitialStateDiagnostics(ClassDeclarationSyntax declaration)
    {
        return Diagnostic.Create(_noInitialStateDescriptor, declaration.Identifier.GetLocation(), declaration.Identifier.ToString());
    }

    public static Diagnostic MethodCannotBeTriggerAndState(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_methodCannotBeTriggerAndStateDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }

    public static Diagnostic MethodMustBeAState(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_methodMustBeAStateDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }

    public static Diagnostic TriggerCannotHaveStateAttributes(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_triggerCannotHaveStateAttributesDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }

    public static Diagnostic MethodMustBePartial(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_methodMustBePartialDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }
    
    public static Diagnostic MethodMustHaveVoidReturnType(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_methodMustHaveVoidReturnTypeDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }

    public static Diagnostic MethodMustHaveNoParameters(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_methodMustHaveNoParametersDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }

    public static Diagnostic TriggerMustBeDefined(MethodDeclarationSyntax declarationNode, string trigger)
    {
        return Diagnostic.Create(_triggerMustBeDefinedDescriptor, declarationNode.Identifier.GetLocation(), trigger, declarationNode.Identifier.ToString());
    }

    public static Diagnostic StateMustBeDefined(MethodDeclarationSyntax declarationNode, string state)
    {
        return Diagnostic.Create(_stateMustBeDefinedDescriptor, declarationNode.Identifier.GetLocation(), state, declarationNode.Identifier.ToString());
    }

    public static Diagnostic TimeSpanMustBeValid(MethodDeclarationSyntax declarationNode, string timeSpan)
    {
        return Diagnostic.Create(_timeSpanMustBeValidDescriptor, declarationNode.Identifier.GetLocation(), timeSpan, declarationNode.Identifier.ToString());
    }

    public static Diagnostic MethodMustReturnTask(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_methodMustReturnTaskDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }

    public static Diagnostic ValueTaskNotSupported(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_valueTaskNotSupportedDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }

    public static Diagnostic MethodMustHaveNoParametersOrCancellationToken(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_methodMustHaveNoParametersOrCancellationTokenDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }

    public static Diagnostic AsyncCallIsNotAwaited(MethodDeclarationSyntax declarationMethodNode, string calls)
    {
        return Diagnostic.Create(_asyncCallIsNotAwaitedDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString(), calls);
    }

    public static Diagnostic AsyncSnippetInSyncStateMachine(MethodDeclarationSyntax declarationMethodNode)
    {
        return Diagnostic.Create(_asyncSnippetInSyncStateMachineDescriptor, declarationMethodNode.Identifier.GetLocation(), declarationMethodNode.Identifier.ToString());
    }
}