using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Twia.StateMachine.CodeGenerator.Builders;
using Twia.StateMachine.CodeGenerator.Declarations;
using Twia.StateMachine.CodeGenerator.Validators;

namespace Twia.StateMachine.CodeGenerator;

[Generator(LanguageNames.CSharp)]
public class StateMachineIncrementalCodeGenerator: IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var syntaxProvider = context.SyntaxProvider;
        var stateMachineDeclaration = syntaxProvider
            .ForAttributeWithMetadataName(StateMachineAttributeNames.StateMachineAttributeName, SyntaxProviderPredicate, (c, ct) => Transform(c, false, ct));
        var asyncStateMachineDeclaration = syntaxProvider
            .ForAttributeWithMetadataName(StateMachineAttributeNames.AsyncStateMachineAttributeName, SyntaxProviderPredicate, (c, ct) => Transform(c, true, ct));

        context.RegisterSourceOutput(stateMachineDeclaration, AddSource);
        context.RegisterSourceOutput(asyncStateMachineDeclaration, AddSource);
    }

    private static void AddSource(SourceProductionContext context, StateMachineDeclaration declaration)
    {
        var validator = new StateMachineValidator();
        if (validator.IsDeclarationValid(context, declaration))
        {
            StateMachineSourceBuilder.AddSource(context, declaration);
        }
    }


    private static bool SyntaxProviderPredicate(SyntaxNode syntaxNode, CancellationToken _)
        => syntaxNode is ClassDeclarationSyntax;

    private static StateMachineDeclaration Transform(GeneratorAttributeSyntaxContext context, bool isAsync, CancellationToken _)
    {
        var classNode = (ClassDeclarationSyntax)context.TargetNode;
        var classSymbol = (INamedTypeSymbol)context.TargetSymbol;

        return new StateMachineDeclaration(classNode, classSymbol, context.SemanticModel, isAsync);
    }
}