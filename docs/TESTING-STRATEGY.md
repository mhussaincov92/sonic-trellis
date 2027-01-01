# SonicTrellis testing strategy

Testing is part of feature implementation, not a cleanup task after the application has grown.

## Build policy

GitHub Actions must **not** run a build for every commit or every PR update.

The Windows validation workflow has only two deliberate triggers:

- A push of a tag whose name starts with `validate-` (for example, `validate-foundation-001`). We create one unique validation tag only when a coherent feature batch is ready.
- `workflow_dispatch`, for manual runs once the workflow is present on the default branch.

There are no branch-push or pull-request triggers. Ordinary commits, draft PR updates and intermediate fixes must not start hosted builds.

A validation tag captures the exact commit being tested. Do not create a validation tag for an incomplete batch. Do not repeatedly move or reuse a validation tag; create a new unique tag for a later validation attempt.

Every validation run follows this sequence:

1. Restore the solution.
2. Run the complete automated test suite.
3. Only if all tests pass, publish the Windows ARM64 build.
4. Only if all tests pass, publish the Windows x64 build.

A failed run is not automatically rerun. First inspect the failure, add or correct the relevant tests, commit the fix, and then create a new validation tag only when the batch is ready to be checked again.

## Test layers

### Unit tests

Fast, deterministic tests for code that does not need Windows UI or real media tools.

Cover:

- Path normalisation, invalid paths, duplicate detection and queue selection.
- Encoder capability descriptions and format-specific setting validation.
- Bitrate unit conversion, supported discrete values, custom ranges and overflow.
- Sample-rate and channel compatibility.
- Profile defaults, overrides and settings snapshots.
- Output path planning, filename collisions and source/destination identity.
- FFmpeg argument construction (including spaces, Unicode, quotes and shell metacharacters).
- Progress parsing and job-state transitions.
- Source-recycling eligibility rules.

Unit tests must include normal values, boundary values, malformed values, missing values and conflicting values. They must not depend on the order in which the test runner executes them.

### Component/integration tests

Use injected interfaces and controlled fixtures so components can be tested without deleting user files or depending on an installed codec.

Cover:

- Process launch success, non-zero exit, missing executable, failed start and captured stderr.
- Cancellation before start, during conversion and after process exit.
- Progress output with partial lines, CR/LF variants, missing duration and malformed fields.
- Output verification with valid, empty, missing, malformed and wrong-format output fixtures.
- FFprobe reports with no audio stream, multiple streams, wrong codec and unexpected duration/sample rate.
- Batch continuation after one file fails; cancellation of remaining work; no premature Completed state.
- Destination already exists under Skip, Overwrite and safe unique-name policies.
- Temporary output cleanup and promotion failure.
- Recycle Bin orchestration with a fake recycler: verify that any failed, cancelled, skipped or unverified item blocks recycling for the whole batch.
- Settings save/load round-trips, invalid configuration and version migrations.

Use fake process and filesystem/recycling adapters for deterministic tests. Do not make an automated test send arbitrary developer files to the real Recycle Bin.

### Windows runtime tests

Run on Windows because the application uses WPF, Windows UI Automation and Windows shell functionality.

Cover:

- ARM64 and x64 application publishing.
- Launch and shutdown on Windows.
- File-picker and queue interactions.
- Real FFmpeg/FFprobe smoke conversions for representative lossy and lossless formats once the backend is implemented.
- Real output probing and metadata/artwork checks.
- Long paths, Unicode paths, spaces, network/removable locations where supported.
- Recycle Bin behaviour using dedicated temporary fixtures and an isolated test environment.

Where an external tool is needed, tests must verify the selected executable's architecture/version and record the exact test tool build. Do not silently skip an unavailable mandatory test dependency.

### Accessibility validation

Automated tests can check names, roles, values, focusable state and selected UI Automation properties. They cannot prove that NVDA's speech output is useful.

Manual NVDA regression is a release gate for:

- Main-window launch and initial focus.
- File menu, keyboard shortcuts and multi-file selection.
- Queue navigation, selection, remove and clear actions.
- Options navigation and validation messages.
- Current-file and whole-batch progress announcements.
- Completion, failure and cancellation announcements.
- Keyboard-only operation at different window sizes.

Announcements must be useful and throttled. Do not send a spoken message for every tiny FFmpeg progress update.

## Batch completion criteria

A coherent implementation batch is not complete merely because it compiles.

Before a batch is marked complete:

- The feature's unit tests cover its normal and failure paths.
- Component/integration tests cover interactions and cancellation/recovery where relevant.
- Existing regression tests remain green.
- The solution restores and compiles.
- The complete test suite passes.
- ARM64 and x64 publish jobs pass.
- NVDA manual checks are completed when the visible UI or its announcements changed.
- Any untested cases or dependencies are explicitly documented.

## Current test coverage

The initial xUnit test project currently covers:

- Queued file path validation and normalisation.
- File name, containing folder and extension extraction.
- Case normalisation and unknown extensions.
- Non-existent path representation (the queue model does not itself open/read audio).
- Duplicate selection, case-insensitive matching and relative/absolute aliases.
- Selection order, invalid path skipping, immutable result collection and input immutability.

Further tests must be added alongside the feature code. The present tests do not yet validate conversion, FFmpeg, bitrate settings, output verification, UI Automation at runtime or Recycle Bin behaviour, because those features are not implemented yet.
