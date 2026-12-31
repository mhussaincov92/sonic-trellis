# SonicTrellis

**An accessible-first, offline Windows audio converter.**

SonicTrellis is a fresh audio-converter project. It takes inspiration from useful workflows in older converters, but it does not carry forward their legacy implementation or dependency tangle.

## Project direction

- Native Windows application with Windows on ARM as a first-class target.
- Separate ARM64 and x64 builds.
- C# / .NET 10 LTS with WPF for the desktop interface.
- Accessibility is a core requirement: keyboard-first operation, meaningful control names, logical focus order, and NVDA testing.
- Local processing only. No account, cloud service, telemetry or network dependency is required for ordinary conversion.
- FFmpeg and FFprobe will run as managed child processes, not as libraries loaded into the app.
- Conversion must be safe: never remove or recycle originals merely because a process started; verify every expected output and require successful completion first.

## Current status

The repository has just been created. The first milestone is an accessible application shell and repeatable builds for win-arm64 and win-x64.

The first shell will support adding, selecting, removing and clearing files in a conversion queue. Actual conversion functionality will be added in a later, separately tested step.

## Planned features

1. Accessible batch conversion queue.
2. Format and codec discovery, conversion profiles and quality settings.
3. FFmpeg/FFprobe process management, progress, cancellation and useful error reporting.
4. Metadata and embedded artwork preservation.
5. Output verification, overwrite protection and optional safe Recycle Bin handling.
6. Audio filters, ReplayGain, cue sheets and other advanced features in later milestones.

CD ripping is deliberately outside the first release scope. It can be evaluated separately once the main converter is stable.

## Build

The desktop project targets .NET 10 for Windows. After the initial project scaffold is added, build it with:

    dotnet restore .\SonicTrellis.sln
    dotnet build .\SonicTrellis.sln -c Release

Publish targets will be documented alongside the build workflow.

## Repository boundaries

SonicTrellis is independent of the legacy TAudioConverter repository and the separate audiobook-creator project. The old converter is a feature/workflow reference only; it is not a code or dependency base for this project.

## Licensing

A project licence has not yet been selected. Do not assume that third-party codecs or binaries can be redistributed until their individual licences and build variants have been checked.
