# Bloody_Clipboard
Bloody Clipboard: Blood-based clipboard history and media reference project

## Native Windows development build

[Windows bridge setup, verification and limitations](native/windows/README.md). An actual unsigned native Windows Forms executable has been compiled and installed for a user with a verified Start menu shortcut. The 0.1.1.1 development build adds mounted recording source controls and retains the exact previous package for rollback. The independent synthetic suite passed 26 tests. Actual synthetic GUI acceptance passed on two Windows systems, including the installed executable, with capture, copy and shortcut controls disabled. Real clipboard operation and Win+V replacement remain under qualification. Capture and shortcuts are off by default. The native bridge currently uses C#; the separate Blood runtime modules are preserved.

## Reviewed Windows feature adapters

- [Steam and Medal reference watcher](native/windows/capture/README.md): 66 author fixture controls, including disposable native watcher events. Independent source review passed; only approved folder metadata and references, no media copies. Mounted into the actual Windows 0.1.1.1 development build. The per user upgrade and Start menu were verified; real recording capture remains under qualification.
- [Encrypted durable history](native/windows/durable/README.md): 57 author fixture controls, including actual in-memory Windows DPAPI roundtrip. Independent source review passed; opt-in history, scope, retention and uncertainty fences. Actual protected NTFS storage and application integration remain open.

## Windows shortcut qualification

[Win+V developer qualification source](native/windows/qualification/winv/README.md) passed 290 independent synthetic controls. The optional fixture is off by default, excluded from the normal application build and not installed or launched. The actual Windows shortcut still requires separate isolated native acceptance.

## v0.1.0 preview.1

An original experimental clipboard history and media reference metadata reducer. It separates clipboard metadata from Steam and Medal media references, applies retention and capacity controls, and checks scoped evidence before querying the shared reference namespace.

The Python implementation is an executable synthetic specification. Blood 0.0.28 now passes an actual offline Linux compiler check and five original VM tests. The reviewed adapter adds seven more tests (12 total); native capture remains unsupported. The Windows signed compiler starts, but its database lock was refused on exFAT before any VM tests executed. See [Blood runtime](docs/BLOOD_RUNTIME.md).

## Quick start

**Human:** download the source preview release, extract it, and open `preview/index.html` in a browser. This is a local interactive demonstration with fictional data; no installation, real clipboard, recording, file access, network or background hooks. The compact title bar, centered search, categories, inspector and settings follow the accepted charcoal design.

**Agent:** read [preview setup](preview/README.md), [runtime](docs/BLOOD_RUNTIME.md), `CATALOG.json` and `QWEN.md`. Run `node preview/test-preview.cjs` and the Python suite. The interface has 11 source checks and 22 actual browser controls across desktop and compact views. Native behavior and global shortcuts require a future verified installer.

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


## Development journal and Blood developer guide

- [Blood developer guide](docs/BLOOD_DEVELOPER_GUIDE.md): pinned compiler, official guides, first pass tests and native boundary.
- [Development history](docs/DEVELOPMENT_HISTORY.md): public prereleases, actual native visual miss and separate acceptance evidence.
- [Proposed workflow](docs/DEVELOPMENT_WORKFLOW.md): draft release gates pending owner acceptance of the actual compact UI.
- [Development catalog](docs/development_catalog.json): structured references, states and next actions.
