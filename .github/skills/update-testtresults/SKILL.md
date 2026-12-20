---
name: update-testtresults
description: Update expected generated-code results for code-generator test files using scripts/New-ExpectedResult.ps1.
---

# Update test results

Use this skill when asked to refresh expected-result (`.e.cs`) files for code-generator tests.

## Procedure

1. Identify the affected test source file(s) under `src/Twia.StateMachine.CodeGenerator.UnitTests/TestFiles`. Pass the source `.cs` file to the script, not an `.e.cs` expected file or a generated `.g.cs` file.
2. From the repository root, run the script for each requested test source:

   ```powershell
   .\scripts\New-ExpectedResult.ps1 'Sync\OnEntryAttribute\SingleAttribute.cs'
   ```

   Replace the example with the repository-relative test path. The script also accepts a path relative to the current directory or an absolute path.
3. For a group of tests under one folder, refresh only that folder with `-PathPrefix`:

   ```powershell
   .\scripts\New-ExpectedResult.ps1 -PathPrefix 'Async'
   ```

   The batch mode builds and runs the tests once to generate output, updates only existing `.e.cs` files under the selected relative path, then verifies the suite. It does not create expected files for source tests that lack them.
4. If the user explicitly asks to refresh every existing expected result, use `-All` instead. For a new test source or one specific test, use the single-file mode above.
5. Allow the script to run its test(s) and verify the updated result(s). Treat a nonzero exit or missing generated output as a failure; report the script output and do not claim the update succeeded.
5. Review the resulting changes. The script normalizes generated version, time, and ID values; do not hand-edit those values or overwrite unrelated expected results. Summarize which expected files changed and whether verification passed.

The script defaults to `Debug` and `net10.0`; pass `-Configuration` or `-Framework` only when the requested test target requires different values.
