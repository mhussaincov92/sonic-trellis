# Conversion requirements and lessons from Spokenloom

This document records the conversion behaviour agreed for SonicTrellis and the reusable ideas inspected in the Spokenloom repository.

## 1. What we learned from Spokenloom

Spokenloom is a native Win32 C++20 audiobook creator. Its MP3 path uses Windows Media Foundation. Useful design details inspected include:

- `src/audio/EncoderSettings.h`: output channel layout, sample rate and target bitrate are explicit settings.
- `src/audio/EncoderCapabilities.h`: each encoder can describe supported channels, sample rates, discrete bitrates, bitrate range and whether custom bitrate is genuinely supported.
- `src/audio/Mp3Encoder.cpp`: the Windows MP3 adapter validates the requested sample-rate/channel/bitrate combination and asks the installed encoder for an exact supported output media type.
- `src/app/OptionsDialog.cpp` and `resources/Spokenloom.rc`: output settings are in an Options dialog with labels and explanatory help text; invalid values are rejected with a message and focus returned to the field.
- `docs/ACCESSIBILITY.md`: standard controls, predictable focus order, meaningful accessible names, progress value changes and throttled status announcements are required.
- `docs/MP3_RUNTIME_TESTING.md`: runtime codec validation uses the same encoder class as the application, not just a compiler test.

Spokenloom's MP3 adapter explicitly reports that its Windows encoder does **not** support arbitrary custom bitrate values, even though the user can enter a numeric bitrate. That distinction is important: a numeric field is not proof that the selected encoder accepts every value.

SonicTrellis should reuse the capability-driven settings and accessibility principles, but its audio path is different: it converts existing audio files. It should not reuse Spokenloom's SAPI speech synthesis pipeline or assume that Media Foundation is the right backend for every format.

## 2. Batch conversion is a first-class feature

### Required user workflow

1. Add multiple audio files in one operation.
2. Review the files in a labelled, keyboard-operable queue.
3. Choose an output format/codec and quality profile.
4. Choose an output folder and filename/collision policy.
5. Start the batch.
6. Follow both current-file and whole-batch progress.
7. Pause/cancel where safely supported; remove pending jobs.
8. Review completed, failed and cancelled items, including actionable error details.

The initial implementation should run one conversion at a time for predictable resource use and progress reporting. Parallel conversion can be evaluated later.

Folder import (including an explicit recursive/non-recursive choice) is a later extension; multi-file selection is required from the start.

### Queue states

Each queued item should have explicit states:

- Pending
- Preparing
- Converting
- Verifying
- Completed
- Failed
- Cancelled
- Skipped (for example, an existing destination when the user chooses Skip)

The queue must never show Completed until the process has exited successfully and the output has passed verification.

A failed item should not silently disappear. The application should record the error and follow a visible queue policy: continue with later files or stop the batch, according to an explicit setting. The default should continue processing remaining files while retaining failed originals.

## 3. Output quality and custom bitrate

### Format-aware controls

The output settings UI belongs under **File > Options**, consistent with Spokenloom's settings discoverability. Use standard controls, labels and nearby help text.

The selected output codec determines which controls are meaningful:

| Output type | Settings SonicTrellis should expose |
|---|---|
| Lossy CBR/ABR formats | Supported bitrate presets and a custom bitrate field when the selected encoder accepts arbitrary values |
| Lossy VBR formats | Quality-based setting where supported; optionally bitrate targeting if the encoder supports it |
| Lossless formats | Compression level or encoder-specific quality options; do not pretend that a fixed target bitrate is meaningful |
| Any format where supported | Sample rate and channel layout, with “Keep source” options where the codec/backend allows them |

### Capability model

Do not hard-code one universal bitrate list. Every encoder adapter must describe the options it actually supports:

- Output codec/container identity.
- Supported channel layouts.
- Sample-rate rules: any valid rate, a discrete supported list, or source passthrough only.
- Bitrate rules: discrete values, allowed minimum/maximum, or no bitrate control.
- Whether arbitrary custom bitrate is supported.
- VBR quality range/options, if available.
- Lossless compression range/options, if available.

The user interface should display bitrate in kb/s for readability, while the internal model uses explicit bits per second. Validate conversion, prevent overflow and reject empty, zero, negative or malformed values.

A user-selected bitrate must be validated together with the selected codec, sample rate and channels. If the exact combination is unsupported, explain why and show valid alternatives. Never silently round, clamp, substitute a different bitrate or resample without the user's request.

### Profiles and per-file overrides

- Provide named starting profiles such as Source/Keep quality, High quality, Balanced and Smaller file where sensible. Profile contents must be documented and codec-specific.
- The default profile applies to every newly added queue item.
- A later UI tranche can allow a selected queue item to override the default profile.
- Capture the chosen output settings into an immutable job snapshot when the batch starts. Changing Options must not modify a conversion already running.
- Persist user preferences and profiles locally. Do not require cloud sync or an account.

## 4. Source files after conversion

The normal cleanup option should be reversible and clearly worded:

**Move original files to the Recycle Bin after the entire batch succeeds.**

- The option is off by default.
- Do not permanently delete originals as the default implementation.
- Do not recycle a source when the batch contains a failed, cancelled, skipped or unverifiable item.
- Verify all expected outputs before considering any source eligible.
- Check that a source path is not also an output path.
- De-duplicate repeated source paths.
- Ensure the source is still the file originally queued; do not recycle a different file that was substituted at the same path while conversion was running.
- Use the Windows Recycle Bin operation and check its result. If recycling cannot be performed (for example, an unsupported path or shell failure), preserve the source and report the issue.
- Record each source that was recycled and each one skipped, with a clear reason.

The policy is intentionally batch-wide: one failure means originals for the entire batch are retained. This is more conservative than deleting each source immediately after its individual conversion.

## 5. Safe output finalisation

Do not write unverified data over a final destination.

1. Resolve destination path and collision policy before conversion.
2. Write to a uniquely named temporary output in the destination directory. Preserve the actual extension in the temporary filename (for example, `track.partial.<unique>.mp3`) so FFmpeg can select the intended muxer.
3. Capture FFmpeg exit code, standard error and cancellation result.
4. Require a successful exit, an existing non-empty file, and a successful FFprobe inspection showing the expected output container and at least one valid audio stream.
5. Promote the temporary output to the final filename only after validation and collision policy are satisfied.
6. Remove or clearly invalidate partial temporary outputs after failure/cancellation.
7. Keep the source unchanged throughout the conversion.
8. Only after the complete batch passes may the optional Recycle Bin action be considered.

No intermediate WAV file should be generated for ordinary file-to-file conversion. FFmpeg can decode the input and encode the requested output in one process.

## 6. Accessibility requirements

- Add files, folders, output format, quality settings and queue actions must all be keyboard-operable.
- Use explicit control names, descriptions/help text and logical focus order.
- Put format settings in **File > Options**, with field labels and explanation of codec-specific limits.
- Validation errors must be announced, must explain how to correct the value, and should return focus to the invalid control.
- Progress must expose current file, current-file progress, whole-batch progress and state as accessible text/value.
- Throttle dynamic announcements to useful milestones. Do not announce every FFmpeg progress update.
- Announce completion, partial failure, cancellation and source-recycling results.
- Provide a textual conversion log that can be reviewed and copied without a mouse.
- The release gate includes manual NVDA testing; successful compilation is not accessibility evidence.

## 7. Implementation order

The initial WPF shell already accepts multiple file selections. The next implementation slices should be:

1. **Conversion settings model and validation — implemented in Core, pending validation:** immutable encoder capability contracts, output profiles and job snapshots, bitrate modes/presets/custom ranges, VBR/lossless quality ranges, sample-rate and channel-layout selection, and strict validation. A dedicated plain `net10.0` test project has been added. The suite has not yet been executed. Runtime FFmpeg capability discovery is not implemented in this stage.
2. **Options UI and persistence — next:** File > Options with named fields/help and settings saved locally; validation must be screen-reader friendly and must present Core validation messages without changing the user's values.
3. **FFmpeg process runner:** architecture-aware executable discovery, safe argument-list construction, process exit/error handling, cancellation and progress parsing.
4. **Batch coordinator:** queue states, sequential execution, per-file and whole-batch progress, continue/stop policy and result summary.
5. **Output finalisation and source recycling:** temporary output, FFprobe validation, collision handling, then the opt-in batch-wide Recycle Bin action.
6. **Runtime and accessibility regression:** representative codecs and files on Windows ARM64 and x64, failure/cancel scenarios, source safety, and manual NVDA validation.

Do not add a non-functional Convert button or a source-deletion checkbox before the corresponding processing and safety logic exists.
