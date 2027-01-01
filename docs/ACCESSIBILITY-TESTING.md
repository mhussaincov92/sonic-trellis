# SonicTrellis NVDA and Windows accessibility test checklist

This is a hands-on release checklist for the actual Windows desktop application. It is deliberately separate from automated unit and UI Automation tests: a control can expose a technically valid name and still be confusing or unusable when NVDA speaks it.

Do not mark an NVDA test as passed because a button has an AutomationProperties.Name value. Listen to the result with NVDA and complete the workflow without a mouse.

## Test setup and evidence

Before testing, record:

- Windows edition, version and build.
- Device architecture: ARM64 or x64.
- SonicTrellis build/commit being tested.
- NVDA version and synthesizer/voice.
- Display scaling and window size.
- Whether Speech Viewer was enabled.

Open the NVDA menu with NVDA+N, open Tools, and enable Speech Viewer. Keep it visible while testing so the exact announcements can be reviewed. The Speech Viewer is evidence of NVDA's actual output; it is not a substitute for listening to the speech.

Use a fresh test queue containing synthetic or disposable sample files. Never use the only copy of personal recordings for destructive workflow testing. The foundation build has no conversion or source-recycling feature, so those scenarios are marked not implemented rather than passed.

## NVDA-01: Launch, window identity and initial focus

1. Start NVDA before launching SonicTrellis.
2. Launch SonicTrellis from its executable.
3. Listen for the application/window title.
4. Determine where keyboard focus starts. Record the control NVDA reports; do not infer focus from the visual position.
5. Press Tab and Shift+Tab to establish that focus moves predictably and does not disappear.
6. Use NVDA+Down Arrow to read the available window text, then return to normal keyboard navigation.

Pass when the window is identified clearly, the initial focus is predictable, and the visible instructions and queue status can be read. Record any silent control, repeated announcement or unexpected focus jump.

## NVDA-02: File menu and keyboard shortcut

1. Press Alt+F to open File.
2. Listen for the File menu and its available commands.
3. Use the arrow keys to move between Add audio files and Exit.
4. Press Escape to close the menu without activating a command.
5. Press Ctrl+O and confirm that it opens the same file-selection workflow as File > Add audio files.
6. Press Escape in the file picker and confirm that the application returns to a usable state.

Pass when menu items are spoken in a meaningful order, the Add command is distinguishable, Ctrl+O works, and cancelling the picker does not strand focus.

## NVDA-03: Add several files

1. Open the file picker using Ctrl+O.
2. Check that NVDA announces the dialog title, file-list control, file-name field, file-type filter and action buttons.
3. Navigate the file list using the keyboard.
4. Select more than one disposable audio file using the file picker's supported multi-selection keys.
5. Confirm the selected names before activating Open.
6. Listen for the queue-addition status announcement.
7. Move to the queue and inspect each row.

Pass when the picker is fully operable without a mouse, multiple files can be selected, the added count is announced, and queue entries can be distinguished. Record whether the list view announces the file name, format and folder in a usable sequence.

Repeat with a duplicate selection. The status must explain that one or more selections were skipped and must report the resulting queue count. It must not imply that a duplicate was added.

## NVDA-04: Queue navigation and selection

1. Tab to the queue.
2. Use Up Arrow and Down Arrow to move between files.
3. Use Home and End to reach the first and last entries.
4. Use the queue's extended-selection behaviour with Control and Shift as appropriate.
5. Listen for the selected row and its column values.
6. Tab to Remove selected and Clear queue without using a mouse.
7. Listen for each button's name and enabled/disabled state.

Pass when the queue can be navigated and selection can be changed from the keyboard, file rows are identifiable, and the action buttons' purpose and state are clear.

## NVDA-05: Remove selected files

1. Select one queue entry.
2. Move to Remove selected and activate it with Enter or Space.
3. Confirm the status announcement reports one removed file and the remaining queue count.
4. Confirm focus remains in a useful location and the queue can still be navigated.
5. Repeat with multiple selected entries.

Pass when the number removed is correct, the remaining entries are intact, the status is spoken once, and the action button becomes disabled when no item remains selected.

## NVDA-06: Clear the queue

1. Ensure at least one disposable entry remains.
2. Tab to Clear queue and activate it with Enter or Space.
3. Confirm that the status says the queue was cleared and reports the removed count.
4. Return to the queue and verify it is empty.
5. Confirm Remove selected and Clear queue are disabled.

Pass when the spoken status matches the actual state and focus remains usable after the collection is emptied.

## NVDA-07: Reading order, labels and UI Automation inspection

Use keyboard navigation and, where available, Microsoft's Inspect or Accessibility Insights for Windows to inspect:

- Main window: role Window and name SonicTrellis audio converter.
- File menu: a named application menu with readable menu items.
- Add, Remove and Clear: role Button and action-specific names.
- Queue: role List/ListView, name Audio conversion queue, useful help text and selection support.
- Queue label: associated with the actual queue control.
- Queue status: name Queue status and Polite live-region setting.
- Button enabled/disabled state after queue changes.

Pass when the UI Automation tree exposes the controls with correct names, roles and states, with no duplicate or generic names that make actions ambiguous.

For a WPF-specific investigation, inspect the actual AutomationPeer and supported patterns. Use AccEvent or UIA Verify when the problem involves missing events or patterns rather than just a property value.

## NVDA-08: Window size, scaling and contrast

1. Test the normal window size.
2. Resize to the minimum supported size of 640 by 440 device-independent units.
3. Maximise and restore the window.
4. Repeat keyboard navigation and queue reading at each size.
5. Test Windows high-contrast mode and a larger display scaling setting.
6. Confirm keyboard focus remains visible and the queue's columns/content remain usable.

Pass when no action becomes unreachable, labels do not become clipped in a way that makes their purpose unclear, and focus order remains consistent. A visual pass alone is not sufficient; repeat the keyboard and NVDA checks.

## NVDA-09: Status announcements and speech quality

For each action, listen to the announcement and inspect Speech Viewer:

- Initial empty queue.
- One file added.
- Several files added.
- Duplicate or invalid selections skipped.
- One file removed.
- Multiple files removed.
- Queue cleared.

Pass when the announcement is accurate, concise, not duplicated, and does not interrupt the user with irrelevant chatter. Future conversion progress must be announced at meaningful milestones, not for every small percentage update.

## Future conversion scenarios

These checks must be added when the corresponding feature exists. Until then, mark them Not implemented, never Passed.

- Options: labels, help text, keyboard navigation and codec-specific controls; confirm that unsupported bitrate presets/custom values, VBR quality, lossless compression, sample rates and channel layouts are explained accurately. Invalid combinations must announce the specific reason and correction, preserve the entered value, and return focus to the invalid field. Verify labels and help text with NVDA Speech Viewer, not only Inspect.
- Conversion: current file, current-file progress, batch progress and state are exposed as text/value; announcements are throttled.
- Failure: the failed file and reason are announced; later files follow the selected continue/stop policy.
- Cancellation: active work stops safely, partial output is not reported as complete, and the queue remains navigable.
- Completion: completed/failed/cancelled counts are announced and can be reviewed without a mouse.
- Source recycling: the opt-in wording is unambiguous, disabled by default, and no original is moved if any job failed, was skipped, cancelled or could not be verified.

## Test record

For each run, record the build and environment above, then mark each scenario Pass, Fail, Blocked or Not implemented. Include a short description of what NVDA actually said and the exact keyboard sequence that caused a problem. A test is not complete when the tester only confirms that a control is visible or has a name in markup.

Do not attach recordings or Speech Viewer output containing private file names or personal information to public issues. Replace them with synthetic filenames and a short reproducible description.
