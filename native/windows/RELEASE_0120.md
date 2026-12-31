# Bloody Clipboard 0.1.2.0 Windows prerelease

A compact native clipboard interface with a single header row, centered search, local Ctrl+F, restrained neutral colors, and separate recent Steam screenshots, Steam recordings and Medal recordings above ordinary clipboard history. The tray and popup policies remain part of the candidate. This is a Windows native bridge; the experimental Blood runtime is separate.

## Verified scope

* 613 retained synthetic native checks pass.
* 3 actual isolated compact geometry and text width checks pass at 420 x 480, 360 x 400 and restored 420 x 480. Actual palette pixels verified at both sizes.
* 2 local synthetic keyboard command checks pass.
* 11 fictional same-volume atomic upgrade, rollback, link custody and mutex controls pass.
* Exact source forward and reverse verified, and independent source and synthetic trial review passed.
* The executable is unsigned. Prior native installation, actual physical shortcut, live tray, provider discovery and outside click behavior are separate live acceptance items. An earlier physical Win+V opened both the application and the Start menu. This release does not claim to fix that residual Start menu behavior.
* The borderless visual design omits the OS resize grip. Compact default and minimum sizes were tested programmatically; normal window close and local glyph drag are available. Real shell tray and focus acceptance remain pending.

## Install and upgrade

Fresh install only: run Install.ps1 in the normal interactive Windows user context. Existing destination or Start shortcut causes refusal. This script does not launch the app or configure startup.

Existing verified version 0.1.1.4: this prerelease intentionally requires a separate upgrade rather than overwriting through the fresh installer. Save or leave any clipboard information you need before exiting the old app; session-only history ends when the app exits. Use the old application's ordinary tray Exit action. Verify the exact closed-process and link identity, then run Upgrade.ps1 -Mode Upgrade with the previously reviewed SHA256 of the existing Start shortcut in ExpectedStartLinkSha256. Run from the owning normal Windows account, not an application sandbox that redirects local known folders.

The upgrade checks the existing binary, candidate, exact shortcut target, arguments and working directory, and holds the existing per-session application mutex while swapping. It verifies a same-directory staging file, snapshots the old Start shortcut without changing it, performs one atomic file replacement, and reads back the exact candidate, old retained executable and unchanged Start shortcut. No user history, registry, capture, startup or launch action is performed. A noncooperating process modifying the file outside the normal app mutex is not covered by an atomic hash compare primitive; uncertain effects stop for immediate inspection.

Rollback: exit the candidate normally, run Upgrade.ps1 -Mode Rollback with the same verified Start shortcut SHA256, and inspect the successful exact readback. The original retained executable remains, and a separate candidate backup is made. The unchanged shortcut continues pointing to the installed executable. Existing staging or backup names cause refusal, never overwrite. If any action is uncertain, inspect exact installed, staged, backup and shortcut identity; no automatic reversal or replay.

Uninstall.ps1 is for an exact matching installed candidate only and requires normal Exit. It does not remove retained recovery backups. Startup or capture permission selection is separate and is not part of install or upgrade.

## Source and attribution

Source and presentation correction: Astra assistant, exact served model revision unavailable. Source carrier SHA256 and executable SHA256 are recorded in MANIFEST.json. Actual Windows native compilation and isolated fixture evidence are represented separately from the unperformed live deployment.
