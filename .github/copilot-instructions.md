# Copilot instructions for Twia.StateMachine

## Build and test

Run commands from the repository root. CI uses the .NET 11 SDK and builds the solution's `net10.0` and `net11.0` targets. Test projects use `MSTest.Sdk` for the MSTest framework and runner; `global.json` selects Microsoft.Testing.Platform for `dotnet test`.

```powershell
dotnet restore Twia.StateMachine.slnx
dotnet build Twia.StateMachine.slnx --configuration Release --no-restore
dotnet test Twia.StateMachine.slnx --configuration Release --no-restore --no-build
```

Run one integration test by its test name:

```powershell
dotnet test src/Twia.StateMachine.IntegrationTests/Twia.StateMachine.IntegrationTests.csproj --framework net11.0 --filter "Name~AsyncMachine_RunsAsyncActionsAndConditions"
```

The generator unit tests are data-driven over sources in `src/Twia.StateMachine.CodeGenerator.UnitTests/TestFiles`. Filter those tests by their displayed `Name`, for example `--filter "Name~Sync - StateMachineAttribute"`.

When generated output intentionally changes, update the matching `.e.cs` snapshot from the repository root with the script below, passing the source `.cs` path relative to `TestFiles`:

```powershell
.\scripts\New-ExpectedResult.ps1 'Sync\OnEntryAttribute\SingleAttribute.cs'
```

For a folder use `-PathPrefix 'Async'`; use `-All` only when all existing expected results should be refreshed. The script runs and verifies the relevant tests; review its snapshot changes before keeping them. There is no separate lint command configured in the repository.

## Architecture

- `src/Twia.StateMachine` contains the public attributes and runtime support referenced by generated state-machine code.
- `src/Twia.StateMachine.CodeGenerator` is a Roslyn incremental source generator. It discovers classes marked with `[StateMachine]` or `[AsyncStateMachine]`, builds a declaration model, validates it, and emits partial-class implementations through the builders. The runtime package project includes the generator assembly under `analyzers/dotnet/cs`, so consuming projects run it at compile time.
- Synchronous and asynchronous machines share the declaration and builder pipeline. Async mode changes generated signatures and dispatch: triggers are processed serially through a per-instance queue, while `Post...` methods enqueue without waiting. The integration tests cover runtime behavior, including queue ordering, cancellation, and failure handling.
- `src/Twia.StateMachine.CodeGenerator.UnitTests` checks both generator diagnostics and generated source. `src/Twia.StateMachine.IntegrationTests` compiles and exercises generated machines; `src/Twia.StateMachine.Example` provides a consuming example.

## Repository-specific conventions

- A machine class and its state/trigger methods are `partial`, allowing the generator to supply implementations. Sync state/trigger methods return `void`; async state/trigger methods return `Task` and may take at most one `CancellationToken` parameter. Do not substitute `ValueTask`.
- States and triggers are declared by attributes. Transitions refer to state and trigger names (usually with `nameof`); conditions and actions are C# snippets in attribute strings, compiled as part of the generated class. Keep generator validation and diagnostics aligned with these declaration rules.
- Each generator test source under `TestFiles` starts with YAML front matter containing `Name` and `Output` (`Source` or `None`), with optional expected `Diagnostics`. A `Source` case has a sibling `.e.cs` expected-output file; the test harness writes the actual generated `.g.cs` to the build output. Keep snapshots in sync using the script above rather than manually changing generated version/time/ID placeholders.
- Generated control-flow bodies use braces, including single-statement bodies. Generated output changes should preserve this convention and be reflected in the expected snapshots.
- Snippets containing async code belong to `[AsyncStateMachine]` declarations. Diagnostics for snippets use `#line` mapping to the attribute argument's source line; retain that mapping when changing snippet emission.
- Test methods use AwesomeAssertions for assertions. 