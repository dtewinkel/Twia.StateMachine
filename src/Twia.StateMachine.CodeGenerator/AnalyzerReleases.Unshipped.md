; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
---|---|---|---
SMG0013 | Generator | Error | Method must return Task
SMG0014 | Generator | Error | ValueTask is not supported
SMG0015 | Generator | Error | Method must have no parameters or a single CancellationToken
SMG0016 | Generator | Error | Asynchronous action or condition requires an asynchronous state machine
SMG0017 | Generator | Warning | Asynchronous call in action is not awaited
