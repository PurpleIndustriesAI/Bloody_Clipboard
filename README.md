# Bloody_Clipboard
Bloody Clipboard: Blood-based clipboard history and media reference project

## Contents

* [Choose the right version](#choose-the-right-version)
* [Historical native Windows development build](#historical-native-windows-development-build)
* [Reviewed Windows feature adapters](#reviewed-windows-feature-adapters)
* [Windows shortcut qualification](#windows-shortcut-qualification)
* [Offline preview quick start](#offline-preview-quick-start)
* [Scope and limitations](#scope-and-limitations)

## Choose the right version

* [Native Windows prerelease v0.1.2.0-windows.1](https://github.com/PurpleIndustriesAI/Bloody_Clipboard/releases/tag/v0.1.2.0-windows.1): this package is separate from the default branch source. Read the [exact release instructions](https://github.com/PurpleIndustriesAI/Bloody_Clipboard/blob/42c6b51c70ac1b89360864bca7c04c5cdefb9e7a/native/windows/RELEASE_0120.md) and [manifest](https://github.com/PurpleIndustriesAI/Bloody_Clipboard/blob/42c6b51c70ac1b89360864bca7c04c5cdefb9e7a/native/windows/manifest.json) first.
* Default branch native source: the local `native/windows/manifest.json` describes the older 0.1.1.4 review candidate. Use matching files from a single release, never mix scripts or executable versions.
* [Offline interface preview](preview/README.md): explores the design with fictional data, without installing a native app.

The native prerelease archive `Bloody_Clipboard_Windows_0.1.2.0_prerelease.zip` is 61,563 bytes. Its published asset SHA256 is `f7c80eb0ce9389e88706b4ccbcf1f1626962b2d15e7fbcc5b806f13bfba9de26`. The unsigned executable is 116,736 bytes with SHA256 `d02562bc79f6dd6509d0c0aaa2077790fbc2239bb11bf35de3c5cecee703b669`. Verify the archive and every member against the exact release manifest before using the matching scripts.

For a fresh install, follow the release guide in the owning Windows user session. The fresh installer refuses an existing destination or Start shortcut. For an existing exact 0.1.1.4 installation, use the distinct verified upgrade route with the existing Start shortcut hash. Backups and rollback stay separate from a fresh install. Session history ends when the old app exits. Do not replay an uncertain replacement; inspect the exact resulting identities.

Release evidence: 613 synthetic native checks, three isolated geometry checks, two local keyboard checks and 11 fictional upgrade controls. The package manifest records live installation, physical Win+V, real recording, tray and outside click acceptance as pending. An earlier physical Win+V also opened Start. The prerelease is unsigned, and the normal Windows trust and reputation requirements remain. No current host status is inferred from the package.

## Historical native Windows development build

[Windows bridge setup, verification and limitations](native/windows/README.md). An actual unsigned native Windows Forms executable has been compiled and installed for a user with a verified Start menu shortcut. The 0.1.1.1 development build adds mounted recording source controls and retains the exact previous package for rollback. The independent synthetic suite passed 26 tests. Actual synthetic GUI acceptance passed on two Windows systems, including the installed executable, with capture, copy and shortcut controls disabled. Real clipboard operation and Win+V replacement remain under qualification. Capture and shortcuts are off by default. The native bridge currently uses C#; the separate Blood runtime modules are preserved.

## Reviewed Windows feature adapters

- [Steam and Medal reference watcher](native/windows/capture/README.md): 66 author fixture controls, including disposable native watcher events. Independent source review passed; only approved folder metadata and references, no media copies. Mounted into the actual Windows 0.1.1.1 development build. The per user upgrade and Start menu were verified; real recording capture remains under qualification.
- [Encrypted durable history](native/windows/durable/README.md): 57 author fixture controls, including actual in-memory Windows DPAPI roundtrip. Independent source review passed; opt-in history, scope, retention and uncertainty fences. Actual protected NTFS storage and application integration remain open.

## Windows shortcut qualification

[Win+V developer qualification source](native/windows/qualification/winv/README.md) passed 290 independent synthetic controls. The optional fixture is off by default, excluded from the normal application build and not installed or launched. The actual Windows shortcut still requires separate isolated native acceptance.

## v0.1.0 preview.1

An original experimental clipboard history and media reference metadata reducer. It separates clipboard metadata from Steam and Medal media references, applies retention and capacity controls, and checks scoped evidence before querying the shared reference namespace.

The Python implementation is an executable synthetic specification. Blood 0.0.28 now passes an actual offline Linux compiler check and five original VM tests. The reviewed adapter adds seven more tests (12 total); native capture remains unsupported. The Windows signed compiler starts, but its database lock was refused on exFAT before any VM tests executed. See [Blood runtime](docs/BLOOD_RUNTIME.md).

## Offline preview quick start

**Human:** download the source preview release, extract it, and open `preview/index.html` in a browser. This is a local interactive demonstration with fictional data; no installation, real clipboard, recording, file access, network or background hooks. The compact title bar, centered search, categories, inspector and settings follow the accepted charcoal design.

**Agent:** read [preview setup](preview/README.md), [runtime](docs/BLOOD_RUNTIME.md), `CATALOG.json` and `QWEN.md`. Run `node preview/test-preview.cjs` and the Python suite. The interface has 11 source checks and 22 actual browser controls across desktop and compact views. The preview does not exercise native behavior or global shortcuts. Use the separate native release guide for installation and qualification.

### Run the synthetic tests

From the repository root:

```sh
python -B -m unittest discover -q
```

The A6 source suite passed 74 tests. An independent source review also passed six additional fictional controls covering admission order, expiry boundary, reference custody and expired equivalence. Those six controls were separate from the tracked suite. No real clipboard, Steam, Medal, file, or network operations are performed by these fixtures.

### Scope and limitations

The current reducer models owner policy, typed capture evidence, monotonic observation time, bounded retained metadata, and lifetime reference bindings. It does not implement native clipboard capture, file or media deletion, actual owner permission verification, system integration, encrypted object storage, durable state across process restarts, or a complete native Blood application. Retention removes metadata only, never the source object or its lifetime handle binding.

The public repository does not currently provide a software license. No additional redistribution license is granted by this preview.

See QWEN.md, WIKI.md, MIND_MAP.md and CATALOG.json for implementation and review guidance.

Source authorship: Astra and OpenAI assistant workers, exact served model variants unavailable. Source review and synthetic execution: independent Astra worker, exact served model variant unavailable. Review date: December 31, 2026 UTC.
