# Win+V qualification source

Original Astra source; exact served model revision unavailable. December 31, 2026 UTC. This optional developer fixture is separate from the normal application and is disabled by default. It is not included in the normal build, installed, registered or automatically launched. No binary is distributed here.

The A5 source was independently reviewed after 290 synthetic assertions passed in the existing Windows compiler fixture. The previous A4 source failed assertion 51: an injected Ctrl down followed by physical Win and V could suppress a nonplain chord. A5 retains finite relevant injected modifier state until the corresponding release, fails open on ambiguous events, and leaves unrelated input alone. The reviewed qualification form was compiled but not launched. No physical keyboard event, live Windows shortcut replacement, clipboard access, hook installation, signed release or actual native acceptance is claimed.

## Build only, then synthetic test

Use an existing Windows .NET Framework compiler. Choose a new authorized disposable output folder, not an active application or user history folder. From this qualification directory:

```powershell
.\Build-Qualification.ps1 -OutputDirectory '<new disposable output folder>'
```

Expected synthetic output: PASS 290 narrow chord synthetic controls. No keyboard hook installed. Optional `-BuildQualification` additionally compiles the separate qualification executable without running it. The build script checks the exact parent native implementation. Existing normal app files remain unchanged. A normal release still needs independent build and privacy review; the resulting compiler fixture is not a signed release.

## Native acceptance boundary

Only an explicitly authorized isolated input station with no sensitive applications, no user activity, no elevated or secure desktop interactions, and an owner-controlled stop procedure may qualify the separate form. Starting it is not part of this source package's test command. The form starts Off; no hook is registered until its explicit Enable button is selected. Verify ordinary Win+V delivery exactly once, ordinary unrelated keystrokes remain unaffected, modifier and injected ambiguity fail open, focus changes and stale permits deny forwarding, disabling/closing confirms native cleanup, and recovery on failure does not silently retry. Use fictional input only and do not collect typed text, keyboard events, clipboard contents or account material. Record only sanitized counts, exact binary identity, OS/version, result/unknown and elapsed times. The fixture does not claim global Windows remap guarantees, visibility across secure desktops, production compatibility, or successful native installation.

The code is an original narrow shortcut qualification, not a keyboard recorder, general input automation, security bypass, or clipboard data collection feature. Rollback of this source overlay removes its dedicated qualification directory only; no normal product files were modified.

## Qwen 4 35B and provenance

Review `QWEN4.md`, `WIKI.md`, and `index.json`. Keep physical acceptance separate from synthetic tests. The exact existing app base is the reviewed canonical native source, SHA256 cfd24c4a202806a6f67faaa433a452444d4afbd23c5e0d85e97d13b6b312382b. Do not add startup registration, a default hook, extra capabilities or native deployment without review.
