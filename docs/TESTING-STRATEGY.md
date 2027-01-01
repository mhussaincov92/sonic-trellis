# SonicTrellis testing strategy

Testing is part of feature implementation, not a cleanup task after the application has grown.

## Build policy

GitHub Actions must **not** run a build for every commit or every PR update.

The Windows validation workflow has only two deliberate triggers:

- A push of a tag whose name starts with validate- (for example, validate-foundation-001). We create one unique validation tag only when a coherent feature batch is ready.
- workflow_dispatch, for manual runs once the workflow is present on the default branch.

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

The current queue tests also deliberately exercise hostile enumerables and generated input sets. These checks are intended to catch accidental multiple enumeration, swallowed programming errors, order changes, duplicate-count drift and quadratic behaviour as the queue grows.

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

A relevant implementation pattern was reviewed in [KiranVSurendran/MediaEditor](https://github.com/KiranVSurendran/MediaEditor): its WPF/FFmpeg smoke runner generates short synthetic media, exercises UI screens on an STA thread, then checks real outputs, metadata, Unicode paths, progress, batch failures and cancellation cleanup. We should reuse the testing pattern, not its application code. In SonicTrellis, generated media must be short, deterministic and isolated under a unique temporary directory; never use a user's personal audio as an automated fixture.

### Accessibility validation

Accessibility is a testable contract, not a visual styling review.

Automated checks should cover:

- Explicit accessible names for the window, every action button, the queue and the status element.
- Useful help text for controls whose purpose or keyboard operation is not self-evident.
- Correct UI Automation control types and supported patterns for buttons and selection controls.
- Queue label-to-control association.
- Live-region configuration and the intended announcement priority.
- Keyboard shortcut and menu command wiring, plus actual keyboard focus traversal through enabled controls.
- Enabled/disabled states as queue contents and selection change.
- Multi-selection behaviour reported through the UI Automation Selection pattern.
- WPF construction and interaction on a dedicated STA thread.

These automated checks inspect WPF markup and real WPF automation peers. They do **not** emulate NVDA speech and must never be described as proof of screen-reader usability.

Manual NVDA regression is a release gate for every visible workflow change. Use the detailed checklist in ACCESSIBILITY-TESTING.md. Test with the Speech Viewer open and record the actual spoken result, not merely whether a control has an AutomationProperties.Name.

Microsoft's [Windows accessibility testing guidance](https://learn.microsoft.com/en-us/windows/uwp/accessibility/accessibility-testing) recommends combining automation with focused assistive-technology testing. The WPF-specific [UI Automation custom control guidance](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/ui-automation-of-a-wpf-custom-control) explains the AutomationPeer model; Microsoft's [UI Automation testing overview](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/using-ui-automation-for-automated-testing) explains how UI Automation can drive application controls.

Useful Windows inspection tools include Accessibility Insights for Windows, Inspect, AccEvent and UIA Verify. Use them to investigate missing names, incorrect roles/patterns, focus changes and live-region events; they complement, rather than replace, NVDA.

Manual NVDA regression currently covers:

- Main-window launch, title, initial focus and reading order.
- File menu, keyboard shortcuts and multi-file file-picker selection.
- Queue row/column announcements, navigation, selection, remove and clear actions.
- Enabled/disabled action states and status announcements.
- Options navigation and validation messages when Options is implemented.
- Current-file and whole-batch progress announcements when conversion is implemented.
- Completion, partial failure and cancellation announcements when conversion is implemented.
- Keyboard-only operation at minimum, normal and enlarged window sizes.

Announcements must be useful and throttled. Do not send a spoken message for every tiny FFmpeg progress update. Prefer meaningful milestones and state changes.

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

The Windows app test project has **83 authored test cases** covering queue rules and WPF accessibility. The new UI-independent Core test project adds **140 authored test cases**, bringing the current authored total to **223**. These are counts of tests written, not passing results: neither the expanded WPF suite nor the new Core suite has been executed.

The current authored coverage includes:

- QueuedAudioFile: full-path canonicalisation; relative and dot-segment paths; filename, containing folder and final extension; hidden/extensionless/trailing-dot names; invariant casing; Unicode and combining characters; a 255-character filename component; root, trailing-separator and explicit directory-marker rejection; embedded-null rejection; future/unknown extensions; get-only properties; and paths that do not exist.
- AudioQueueSelection: existing and within-selection duplicates; case and separator aliases; dot-segment aliases; different folders with the same filename; current-queue seeding; invalid/null selections and continued processing; Unicode and unknown formats; no file-existence requirement; stable order and counts; read-only results through collection interfaces; snapshot behaviour; single enumeration; propagation of unexpected iterator failures; a deterministic 2,048-path generated adversarial set; UNC path canonicalisation without contacting a share; and a 10,000-entry stress input containing 5,000 unique paths and 5,000 duplicates.
- WPF accessibility markup: window/control names; button help text; queue description and extended selection; label targeting; polite status live region; menu mnemonics; Ctrl+O wiring; and keyboard tab-stop declarations.
- WPF runtime smoke: STA-thread construction; actual automation peers, control types and Invoke/Selection patterns; accessible help text; live-region metadata; Open command bindings; keyboard focus traversal; initial button states; multi-selection and UI Automation selection reporting; remove; clear; and the resulting status/action states.
- Core capability contracts: positive and duplicate bitrate presets; inclusive custom ranges; invalid range endpoints; sample-rate and channel capability invariants; read-only copied collections; encoder identifiers; and quality-range boundaries.
- Core settings validation: encoder matching; default, constant, average, VBR and lossless modes; missing and conflicting fields; discrete presets and custom bitrate edges; quality boundaries; sample-rate and channel compatibility; aggregation order; actionable property-specific errors; and generated boundary-value sweeps.
- Core bitrate parsing and profiles: invariant kb/s parsing across Windows cultures, precision without rounding, zero/negative/malformed input, overflow, immutable profile identity and independent job snapshots.

The Core project targets plain `net10.0`; its tests do not need WPF, NVDA, FFmpeg or an installed codec. They validate declared capabilities only and do not query real encoder builds.

These tests validate bitrate/settings rules against declared capability fixtures, but they do not yet query real FFmpeg encoder capabilities. They also do not validate conversion, FFmpeg process execution, output verification, real media metadata, progress parsing, cancellation of a conversion process or Recycle Bin behaviour. Those features do not exist yet and must receive their own focused unit and integration suites when implemented.

The WPF runtime test is an automated smoke check, not a substitute for manual NVDA testing. The first manual accessibility run must still be recorded separately.

## Future test design rules

- Prefer deterministic generated fixtures over private or downloaded media.
- Never let a test write over a developer's original file.
- Use fake process, clock, filesystem and Recycle Bin adapters for failure-path coverage.
- Use unique temporary directories and clean them in finally blocks.
- Test cancellation at multiple points, including just before and just after process completion.
- For output checks, independently inspect the produced file rather than trusting only an exit code.
- Add regression fixtures for every real-world bug that can be reproduced safely.
- Keep test reports explicit about skipped prerequisites; a missing mandatory dependency is not a passing test.
