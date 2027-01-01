# SonicTrellis architecture

## Initial technology choices

- **Language/runtime:** C# on .NET 10 LTS.
- **Desktop UI:** Windows Presentation Foundation (WPF).
- **Primary targets:** Windows ARM64 and Windows x64.
- **Accessibility:** native Windows UI Automation, with NVDA keyboard testing as a release requirement.
- **Conversion backend:** FFmpeg and FFprobe as child processes. Do not load FFmpeg libraries into the WPF process.
- **Operation:** local/offline by default. No account, cloud processing, telemetry or background network service.

.NET 10 is selected as the current LTS line. The application will be built separately for win-arm64 and win-x64.

## Architectural boundaries

The solution will grow into these logical areas as features are implemented:

- **App:** WPF windows, commands, accessible status, focus handling and user settings.
- **Core:** currently contains UI-independent encoder-capability contracts, immutable output settings and job snapshots, validation and bitrate parsing. It targets `net10.0` and must not depend on WPF, FFmpeg binaries or the Windows shell. Queue rules, conversion plans, job state and output verification are planned Core responsibilities, but have not yet been moved or implemented there.
- **Infrastructure:** process launching, FFmpeg/FFprobe discovery, metadata access, output staging and filesystem operations.
- **Tests:** unit tests for queue safety, settings validation, command construction, process result handling, output verification and source-recycling eligibility.

The solution now has a UI-independent **Core** class library targeting plain `net10.0`, plus the Windows WPF **App**. The App references Core; Core has no WPF dependency and can be tested without a Windows desktop session. Infrastructure will be introduced when the FFmpeg/FFprobe process boundary has a tested responsibility to own.

## Accessibility rules

- Every interactive control must have a useful accessible name and, where necessary, help text.
- All primary workflows must be possible from the keyboard.
- Focus order must follow the visual/logical order.
- Dynamic queue and conversion status must be exposed to UI Automation and tested with NVDA.
- Never rely on colour, icons or visual-only progress to communicate state.
- Errors must explain what happened and what the user can do next.
- Progress announcements must be throttled to useful milestones; do not flood NVDA with every process update.
- Accessibility is tested during development, not left as a final polish task.

WPF provides UI Automation integration, but that does not guarantee that every custom interaction is accessible. NVDA verification remains mandatory.

## Batch conversion model

- Adding multiple files to the queue is a primary workflow. Folder import can be added after file-queue handling is stable.
- Each item has an explicit state: Pending, Preparing, Converting, Verifying, Completed, Failed, or Cancelled.
- The user can remove pending items and cancel the active conversion. Cancellation must not mark a partial output as completed.
- Overall queue progress and current-file progress are distinct and exposed as accessible text/value.
- Start with predictable, conservative concurrency (one conversion at a time); add parallel conversion only after resource and accessibility testing.
- A failure in one item should be recorded clearly. The queue policy for continuing or stopping on errors must be explicit, never implicit.
- A batch is eligible for source recycling only when every selected conversion has completed and every output has passed verification. Any failure, cancellation, skipped item or unverifiable output keeps all source files.

## Output settings and encoder capabilities

Settings belong in a user-visible **File > Options** area, with accessible labels, help text, current values and validation messages. Defaults and named output profiles should persist locally.

A conversion profile can specify:

- Output container and audio codec.
- Bitrate mode: encoder default, supported preset, or a custom value when genuinely supported.
- Sample rate, including “keep source” where supported.
- Channel layout, including “keep source”, mono and stereo where supported.
- VBR quality for codecs that provide a quality-based mode.
- Compression level for lossless formats where applicable.

Do not present bitrate as a universal setting. Lossless formats do not have a meaningful fixed target bitrate; some lossy encoders accept a range, some accept discrete values, and some expose quality rather than bitrate.

The selected encoder must describe its actual capabilities: supported channel layouts, sample rates, discrete bitrates or minimum/maximum range, whether a custom bitrate is accepted, and quality/compression controls. Validate the complete combination before starting a job. Never silently clamp, round, substitute or resample to a different value. Explain the unsupported combination and let the user correct it.

Display bitrate in familiar kb/s units but store and pass it using explicit bits-per-second values. Unit conversions must be checked for overflow and invalid input.

A default profile applies to all newly queued items. Later, selected queue items may override the defaults individually. The exact profile used by each job is captured when conversion starts so later settings changes cannot mutate a running job.

## Conversion process rules

- FFmpeg and FFprobe will be launched with an argument list, not a shell command string.
- The app will capture process exit codes, standard output and standard error without blocking the UI thread.
- Cancellation must terminate the relevant process tree safely.
- No intermediate WAV file is created for ordinary file-to-file conversion.
- Write to a uniquely named temporary output in the destination directory, preserving the real output extension so FFmpeg selects the right muxer.
- Only after FFmpeg exits successfully should FFprobe verify the container and expected audio stream, and the output pass file existence and non-zero-size checks.
- Promote a verified temporary output to its final destination only after collision/overwrite policy is satisfied. Remove or clearly invalidate partial outputs after failure.
- The original source is never deleted during an individual conversion step.

## Safe source removal

The user-facing option should be worded **Move original files to the Recycle Bin after the entire batch succeeds**. It is unchecked by default. Do not implement irreversible permanent deletion as the ordinary cleanup path.

The eligibility check must confirm:

1. Every requested item in the batch reached Completed.
2. Every output passed verification.
3. No item was skipped, failed or cancelled.
4. The source path is not also an output path.
5. The source is still the same file that was queued (avoid acting on a replaced path).
6. The Windows Recycle Bin operation reports success.

If any condition fails, leave every original in place and explain why recycling was skipped. Log each recycled source and each skipped/failed attempt. The option must be tested for duplicate inputs, multiple outputs, cue/playlist-derived inputs if later supported, removable/network locations and long paths.

## Testing and build cadence

Every feature must add unit and integration tests for its normal, boundary and failure behaviour before it is considered complete. Batch conversion, encoder settings, process cancellation, output verification and source recycling each have explicit test obligations; see [the testing strategy](TESTING-STRATEGY.md).

Hosted GitHub Actions do not run on every commit or PR update. A deliberate push of a unique `validate-*` tag (or manual dispatch after the workflow is on the default branch) restores the solution, runs the complete test suite, and publishes ARM64 and x64 only after the tests pass.

## Dependency policy

- Avoid adding NuGet packages without a clear need.
- Prefer maintained, auditable dependencies with licences suitable for redistribution.
- Record third-party versions, architectures, licences and hashes.
- Optional codec backends must not make the application fail at startup when absent.
- No 32-bit DLLs are to be loaded into the 64-bit application process.

## Packaging policy

- Build distinct ARM64 and x64 outputs.
- Keep FFmpeg/FFprobe as separately versioned external executables initially.
- Evaluate self-contained/single-file packaging only after the app and external-tool layout is stable.
- The app must never download codecs or execute an update without the user's explicit action.

## Out of scope for the first foundation milestone

- Actual audio conversion.
- CD ripping and optical-drive handling.
- Playback preview.
- Network features, account sign-in or cloud processing.
- Automatic source deletion.
