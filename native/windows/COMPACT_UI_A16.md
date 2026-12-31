# Compact Windows interface A1.6

Status: independently reviewed source and isolated native fixture only. Candidate assembly 0.1.2.0. No binary or installer is distributed by this source review branch.

## Visual result

The new original WinForms interface uses a single compact header, small glyph, centered search, visible Ctrl+F hint, More and Close. It follows the visual direction of the public [Argus 0.10.1 theme reference](https://github.com/Ray-lea/Argus/blob/v0.10.1/resources/theme.json); no Argus source or assets are copied. The interface uses its own drawing code, neutral charcoal surfaces, muted text and soft lavender selection. High contrast uses the existing system colors and rendering.

The default popup is 420 × 480 at 96 DPI. Programmatic 360 × 400 minimum and restored geometry were checked. A borderless window has no separate OS title bar or native resize grip; local drag is available on the header glyph. Close and Escape use the previous tray or close behavior, and Ctrl+F selects the search field. Escape respects owned open menus and dialogs. The main history remains searchable with recent media reference groups; capture and shortcut controls remain inside menus.

## Verification and limits

Actual isolated Windows compile passed with warnings treated as errors. 613 retained synthetic tests passed (59 clipboard, 82 controller, 98 metadata, 290 chord, 79 shortcut, 5 fictional startup). Three geometry and palette controls plus two local synthetic key command controls passed. Exact candidate executable: 116736 bytes, SHA256 `d02562bc79f6dd6509d0c0aaa2077790fbc2239bb11bf35de3c5cecee703b669`. Exact reviewed source including the assembly version literals is SHA256 `2671f921aa873716bd7474dbf1bc58e78c506f9d003a489646d05eca71e6c233`. See [source manifest](manifest-compact-a16.json).

Independent incremental and cumulative rollback matched the original source bytes. The original tray, capture consent, shortcut controller and native imports were preserved. The isolated fixture does not establish actual shell tray behavior, physical Win+V, outside click behavior, real clipboard capture, media discovery, startup persistence or a native installation. Clipboard history remains session scoped; exiting can discard in-memory history. The source is a C# native bridge; Blood integration remains separate.

## Build and rollback

Use the existing [Build.ps1](Build.ps1) in a fresh isolated reviewed Windows checkout and retain its synthetic test outputs. The reviewed strict compiler run used warnings as errors; do not infer identical binary bytes from a rebuild. The existing Install.ps1, Uninstall.ps1 and manifest.json are deliberately unchanged and identify an earlier binary. The matching 0.1.2.0 review package and install metadata are separate work in progress. Do not use the previous installer to install this candidate or treat this branch as a release.

Restore the exact parent source by reverting this review change in an isolated checkout, not by overwriting an active installation. Preserve the prior verified package and obtain normal exit approval when session history may be lost. Test the requested actual native shortcut, normal local tray and outside dismissal, and approved fictional clipboard marker/readback separately. Never send global synthetic input to a game or replay an uncertain hook effect.

Source and native fixture: Astra; independent review: Orion, exact served model variants unavailable. Qwen 4 35B: verify the source and all retained controls before any new build; keep the private capture consent and release rollback gates unchanged. Add this design to shared modular styles only after the final actual window is accepted.
