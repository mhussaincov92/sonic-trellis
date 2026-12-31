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
- **Core:** queue rules, conversion plans, format/profile models and output verification. This layer should not depend on WPF.
- **Infrastructure:** process launching, FFmpeg/FFprobe discovery, metadata access and filesystem operations.
- **Tests:** unit tests for queue safety, command construction, process result handling and output verification.

The first scaffold intentionally has only the App project. Additional projects will be introduced when there is a tested responsibility to put in them.

## Accessibility rules

- Every interactive control must have a useful accessible name and, where necessary, help text.
- All primary workflows must be possible from the keyboard.
- Focus order must follow the visual/logical order.
- Dynamic queue and conversion status must be exposed to UI Automation and tested with NVDA.
- Never rely on colour, icons or visual-only progress to communicate state.
- Errors must explain what happened and what the user can do next.
- Accessibility is tested during development, not left as a final polish task.

WPF provides UI Automation integration, but that does not guarantee that every custom interaction is accessible. NVDA verification remains mandatory.

## Conversion process rules

- FFmpeg and FFprobe will be launched using argument lists, not shell command strings.
- The app will capture process exit codes, standard output and standard error without blocking the UI thread.
- Cancellation must terminate the relevant process tree safely.
- The queue must distinguish pending, running, succeeded, failed and cancelled items.
- An output is not successful merely because the process started or created a file. Validate existence, non-zero length and successful process completion.
- The original source is never deleted automatically. Any later Recycle Bin option must be off by default and run only after the entire applicable queue succeeds and all expected outputs pass validation.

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
