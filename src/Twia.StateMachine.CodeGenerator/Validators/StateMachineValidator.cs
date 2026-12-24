using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Twia.StateMachine.CodeGenerator.Declarations;

namespace Twia.StateMachine.CodeGenerator.Validators;

public class StateMachineValidator : BaseValidator
{
    protected override void MethodsSignaturesAreCorrect(SourceProductionContext context, StateMachineDeclaration declaration)
    {
        base.MethodsSignaturesAreCorrect(context, declaration);
        foreach (var declarationMethod in declaration.Methods)
        {
            var node = (MethodDeclarationSyntax)declarationMethod.Node;

            if (declaration.IsAsync)
            {
                if (declarationMethod.IsState || declarationMethod.IsTrigger)
                {
                    if (declarationMethod.IsValueTaskReturnType)
                    {
                        context.ReportDiagnostic(StateMachineGeneratorDiagnostics.ValueTaskNotSupported(node));
                    }
                    else if (!declarationMethod.IsTaskReturnType)
                    {
                        context.ReportDiagnostic(StateMachineGeneratorDiagnostics.MethodMustReturnTask(node));
                    }

                    if (declarationMethod.HasParameters && declarationMethod.CancellationTokenParameterName is null)
                    {
                        context.ReportDiagnostic(StateMachineGeneratorDiagnostics.MethodMustHaveNoParametersOrCancellationToken(node));
                    }
                }

                foreach (var transition in declarationMethod.Transitions)
                {
                    if (transition.UnawaitedActionCalls is { } calls)
                    {
                        context.ReportDiagnostic(StateMachineGeneratorDiagnostics.AsyncCallIsNotAwaited(node, calls));
                    }
                }

                continue;
            }

            if ((declarationMethod.IsState || declarationMethod.IsTrigger) && declarationMethod.ReturnType is not CommonTypeNames.Void)
            {
                context.ReportDiagnostic(StateMachineGeneratorDiagnostics.MethodMustHaveVoidReturnType(node));
            }
            if ((declarationMethod.IsState || declarationMethod.IsTrigger) && declarationMethod.HasParameters)
            {
                context.ReportDiagnostic(StateMachineGeneratorDiagnostics.MethodMustHaveNoParameters(node));
            }

            if (declarationMethod.Transitions.Any(transition =>
                    transition.ConditionKind != SnippetKind.Sync || transition.ActionKind != SnippetKind.Sync))
            {
                context.ReportDiagnostic(StateMachineGeneratorDiagnostics.AsyncSnippetInSyncStateMachine(node));
            }
        }
    }
}
