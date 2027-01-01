# SonicTrellis

**An accessible-first, offline Windows audio converter.**

SonicTrellis is a fresh audio-converter project. It takes inspiration from useful workflows in older converters and the Spokenloom audiobook creator, but it does not carry forward their legacy implementation or dependency tangle.

## Project direction

- Native Windows desktop application, with Windows on ARM as a first-class target.
- Separate ARM64 and x64 builds.
- C# / .NET 10 LTS with WPF for the desktop interface.
- Accessibility is a core requirement: keyboard-first operation, meaningful control names, logical focus order, and NVDA testing.
- Local processing only. No account, cloud service, telemetry or network dependency is required for ordinary conversion.
- FFmpeg and FFprobe will run as managed child processes, not as libraries loaded into the app.
- Batch conversion is a primary workflow, not an afterthought.
- Conversion must be safe: verify every expected output and require successful completion before offering to move original files to the Recycle Bin.

## Current status

The first foundation build provides an accessible multi-file queue shell: add, select, remove and clear files. The test project now contains 83 authored test cases across queue/path edge cases, large generated selections, WPF UI Automation contracts and a Windows STA queue smoke test. The suite has not yet been executed. A separate NVDA-first manual test checklist is in [docs/ACCESSIBILITY-TESTING.md](docs/ACCESSIBILITY-TESTING.md). SonicTrellis does not yet convert audio; the conversion engine, output settings and source-recycling behaviour are planned features, not implemented functionality.

## Planned conversion features

1. Batch conversion of multiple files and, later, folders.
2. Output format and codec selection, with named presets.
3. Custom bitrate for codecs that genuinely support it; codec-specific supported values and ranges must be validated rather than silently changed.
4. Sample-rate and channel options, including “keep source” where supported.
5. VBR quality controls for codecs that expose quality-based modes, and compression-level controls for lossless formats.
6. Per-file and overall batch progress, cancellation, useful error reporting and clear queue states.
7. Metadata and embedded artwork preservation where the destination format supports them.
8. Output verification, safe temporary-output finalisation and overwrite protection.
9. Optional **Move original files to Recycle Bin after the entire batch succeeds**. This is off by default; originals remain untouched after any failed, cancelled, skipped or unverified job.
10. Audio filters, ReplayGain, cue sheets and other advanced features in later milestones.

CD ripping is deliberately outside the first release scope. It can be evaluated separately once the main converter is stable.

## Spokenloom ideas being reused

Spokenloom's useful lessons include a File > Options settings area, clear labels and help text, keyboard-operable native controls, progress announcements throttled to useful milestones, explicit validation of sample-rate/channel/bitrate combinations, and not silently substituting unsupported output settings.

SonicTrellis applies these principles to file-to-file conversion. It will use an encoder-capability model because valid settings differ by format and encoder; a setting supported by one encoder must not be assumed to work in another.

See [conversion requirements](docs/CONVERSION-REQUIREMENTS.md) and [architecture](docs/ARCHITECTURE.md).

## Build

The desktop project targets .NET 10 for Windows. After the initial project scaffold is added, build it with:

    dotnet restore .\SonicTrellis.sln
    dotnet build .\SonicTrellis.sln -c Release

Publish targets are `win-arm64` and `win-x64`. Hosted validation runs only when a deliberately created `validate-*` tag is pushed, or by manual dispatch once the workflow is on the default branch. The complete test suite runs first; ARM64 and x64 publish jobs run only if the tests pass. It is not triggered by ordinary commits or PR updates. See [the testing strategy](docs/TESTING-STRATEGY.md).

## Repository boundaries

SonicTrellis is independent of the legacy TAudioConverter repository and the Spokenloom audiobook-creator project. Spokenloom is a source of applicable design lessons, not a code or dependency base for SonicTrellis.

## Licensing

A project licence has not yet been selected. Do not assume that third-party codecs or binaries can be redistributed until their individual licences and build variants have been checked.
