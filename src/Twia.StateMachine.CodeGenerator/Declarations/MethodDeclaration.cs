using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Twia.StateMachine.CodeGenerator.Declarations;

[Equatable]
public sealed partial record MethodDeclaration : Declaration
{
    public MethodDeclaration(MethodDeclarationSyntax node, IMethodSymbol method, IList<AttributeData> attributes, SemanticModel semanticModel) : base(node)
    {
        Name = node.Identifier.ToString();
        Modifiers = node.Modifiers.ToString();
        ReturnType = method.ReturnType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        IsPartial = node.Modifiers.Any(SyntaxKind.PartialKeyword);
        IsState = attributes.Any(attribute => attribute.GetFullName() == StateMachineAttributeNames.StateAttributeName 
                                              || attribute.GetFullName() == StateMachineAttributeNames.InitialStateAttributeName);
        IsTrigger = attributes.Any(attribute => attribute.GetFullName() == StateMachineAttributeNames.TriggerAttributeName);
        IsInitial = attributes.Any(attribute => attribute.GetFullName() == StateMachineAttributeNames.InitialStateAttributeName);

        var index = 1;

        foreach (var attributeData in attributes)
        {
            var transitionCount = Transitions.Count;
            switch (attributeData.GetFullName())
            {
                case StateMachineAttributeNames.OnEntryAttributeName:
                    Transitions.Add(new OnEntryTransitionDeclaration(attributeData));
                    break;

                case StateMachineAttributeNames.OnExitAttributeName:
                    Transitions.Add(new OnExitTransitionDeclaration(attributeData));
                    break;

                case StateMachineAttributeNames.TransitionAttributeName:
                    Transitions.Add(new OnTriggerTransitionDeclaration(attributeData));
                    break;

                case StateMachineAttributeNames.TransitionAfterAttributeName:
                    Transitions.Add(new TransitionAfterDeclaration(Name, index++, attributeData));
                    break;

                case StateMachineAttributeNames.TriggerlessTransitionAttributeName:
                    Transitions.Add(new TriggerlessTransitionDeclaration(attributeData));
                    break;

                case StateMachineAttributeNames.InternalTransitionAttributeName:
                    Transitions.Add(new InternalTransitionDeclaration(attributeData));
                    break;

                case StateMachineAttributeNames.InternalAfterAttributeName:
                    Transitions.Add(new InternalAfterDeclaration(Name, index++, attributeData));
                    break;

                case StateMachineAttributeNames.InternalAfterEveryAttributeName:
                    Transitions.Add(new InternalAfterEveryDeclaration(Name, index++, attributeData));
                    break;
            }

            if (Transitions.Count > transitionCount)
            {
                Transitions[^1].SetSourceLocations(attributeData);
                Transitions[^1].SetSnippetKinds(semanticModel, node.Identifier.SpanStart);
            }
        }

        foreach (var parameter in node.ParameterList.Parameters)
        {
            var parameterSymbol = method.Parameters.First(p => p.Name == parameter.Identifier.ToString());
            Parameters.Add(new ParameterDeclaration(parameter, parameterSymbol));
        }
    }

    public string Name { get; }

    public string Modifiers { get; }

    /// <summary>
    /// The modifiers with 'async' added just before 'partial', which is where the compiler wants it.
    /// </summary>
    public string AsyncModifiers => string.Join(" ", Modifiers
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        .SelectMany(modifier => modifier == "partial" ? new[] { "async", modifier } : new[] { modifier }));

    /// <summary>
    /// Only the accessibility part of the modifiers, e.g. 'public' or 'protected internal'. Private when not specified.
    /// </summary>
    public string Accessibility
    {
        get
        {
            var accessibility = string.Join(" ", Modifiers
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                .Where(modifier => modifier is "public" or "protected" or "internal" or "private"));
            return accessibility.Length > 0 ? accessibility : "private";
        }
    }

    public string ReturnType { get; }

    public bool IsPartial { get; }
    
    public bool IsState { get; }

    public bool IsTrigger { get; }

    public bool IsInitial { get; }

    public bool HasParameters => Parameters.Count > 0;

    public bool IsTaskReturnType => ReturnType == CommonTypeNames.Task;

    public bool IsValueTaskReturnType => ReturnType.StartsWith(CommonTypeNames.ValueTaskPrefix, StringComparison.Ordinal);

    /// <summary>
    /// Name of the single CancellationToken parameter, when the method has exactly that one parameter. Otherwise null.
    /// </summary>
    public string? CancellationTokenParameterName
        => Parameters.Count == 1 && Parameters[0] is { ParameterType: CommonTypeNames.CancellationToken, Modifiers: "" }
            ? Parameters[0].Name
            : null;

    public bool HasTransitions => Transitions.Count > 0;

    [SequenceEquality]
    public List<ParameterDeclaration> Parameters { get; } = [];

    [SequenceEquality]
    public List<TransitionDeclaration> Transitions { get; } = [];
}