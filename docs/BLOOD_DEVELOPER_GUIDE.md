# Blood developer guide

Status: documentation proposal for review. As of 2026-12-31 UTC. Author: Astra (OpenAI assistant, exact served model revision unavailable). No compiler, operating system or application changes were performed to prepare this guide.

## 1. Identify the language and lock its version

The compiler is Anomaly Blood, not another language or product named Blood. Use the [official project](https://github.com/anomalyco/blood), [version 0.0.28 release](https://github.com/anomalyco/blood/releases/tag/v0.0.28) and [signed release commit](https://github.com/anomalyco/blood/commit/c3b7430d145ebedb7248e0b92a86780d14c8c211). Its [MIT license](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/LICENSE) applies to upstream Blood; it does not grant a license to Bloody Clipboard.

The tag is an immutable release. Do not substitute a newer compiler because the project manifest pins 0.0.28. Upstream calls the language early prealpha, with no compatibility guarantee before 1.0. The ownership checker has limitations; crypto and TLS are unaudited and unsuitable for production. The newer AWS-LC and Argon2 backend does not remove that warning. The 0.0.28 tagged agent skill itself describes the 0.0.27 syntax snapshot, so check actual compiler behavior rather than assuming every example is current.

## 2. Install or select the exact compiler

Read the [tagged README](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/README.md), [Windows bootstrap guide](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/windows-bootstrap.md) and [targets](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/targets.md). Obtain the official package from the release and compare its SHA256 to the official manifest before extraction. Known historical Linux archive and executable digests, test scope, and limitations are recorded in [Blood runtime](BLOOD_RUNTIME.md). Use a separate versioned directory and isolated store, never share a writable store between parallel workers, never overwrite a working compiler during qualification.

Linux x86_64 needs supported glibc, Clang 16+ and appropriate CPU. Mac arm64 requires macOS 15+ and Xcode command line tools. Windows x86_64 is experimental and requires Clang 16+, lld-link, MSVC C++ build tools and Windows SDK for native linking. Windows uses the manual release installer for upgrades; the [tagged installer](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/tools/install/install.ps1) supports an offline archive with checksum and an alternate install root without updating PATH. Only use it with an explicitly approved scope and ordinary installation controls. Do not run scripts streamed directly from the network. Do not replace the current compiler merely to clear a test failure.

Existing Windows VM execution was prevented by an exFAT store lock refusal (EINVAL). This is filesystem evidence, not proof of a compiler or ABI failure. First reproduce on a healthy, authorized isolated NTFS volume; verify actual disk identity, capacity, store access and compiler version. Keep the OS volume and any other protected destination untouched unless separately authorized. Record unavailable prerequisites instead of bypassing permissions.

## 3. Daily development loop

Consult the [tagged agent skill](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/skills/blood/SKILL.md), [guide index](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/README.md) and [compiler workflow](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/compiler-workflow.md). Check the package catalog and actual signatures before hand writing an existing helper.

Example commands for a prepared Linux shell, from this project root, after choosing the verified compiler and making the standard library store available. This is a proposed repeatable qualification sequence; it was not executed as part of the documentation proposal.

```sh
export BLOOD_DB="$(mktemp -d)"
export BLOOD_OFFLINE=1
blood --version
blood guide
blood guide language
blood pkg search clipboard
blood map --sig 'std.*clipboard*'
blood check
blood test --engine vm
blood lint
python -B -m unittest discover -q
node preview/test-preview.cjs
```

Stop if the compiler is not 0.0.28, an expected test is missing, or a command fails. Record the exact failed command, exit status, compiler identity, expected and observed outcomes, and safe next action. For an executable package with an actual reviewed entry point run the appropriate `blood build ENTRY -o OUT` and then qualify the artifact; this project manifest has no native entry point. Do not invent one or claim that a pure VM test builds an executable.

## 4. Read the version matched guides before coding

| Reference | Project application |
|---|---|
| [Language](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/language.md) | Verify namespace, syntax and exported signatures. |
| [Ownership](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/ownership.md) | Distinguish owned metadata from borrowed bytes; explicitly retain only intended metadata. |
| [Effects](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/effects.md) | Explicit service requirements and typed failure; no hidden I/O. |
| [Bytes](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/bytes.md) | Bounded payload validation, text decoding and truncation. |
| [Packages](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/packages.md) | Pin dependency contents; inspect package caps and test caps, no broad grants. |
| [Concurrency](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/concurrency.md) | Model watcher lifetime, cancellation and races deterministically before real threads. |
| [Testing](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/testing.md) | Exercise VM fixtures, independent oracles, seeded repros and reachability. |
| [UI](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/ui.md) | Separate view and state, qualify actual native output. |
| [Performance](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/perf.md) | Measure comparable old and new runs before optimizing. |
| [FFI](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/ffi.md) | Explicit ABI, symbols, callback and capability grants; hashed archive custody. |
| [Style](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/style.md) | Reuse language idioms and small interfaces. |
| [Naming](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/naming.md) | Keep names meaningful and consistent. |
| [Traps](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/traps.md) | Investigate refusals instead of retrying or expanding capabilities. |
| [Upgrading](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/upgrading.md) | Separate version migration with exact API and lock change review. |

Upstream [UI package](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/pkg/ui/README.md) has different native prerequisites on each OS. Its [desktop sibling](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/pkg/ui/desktop/README.md) has an unsupported Linux desktop shim and unsupported services on Windows. A generic Blood UI build does not establish cross platform clipboard replacement. Qualify Mac, Windows and Linux through their actual supported input routes separately.

## 5. Bloody Clipboard architecture and verification

- `history.blood`, `history_tests.blood`: pure history metadata model and original five VM cases.
- `adapter.blood`, `adapter_tests.blood`: disabled default pure custody gate, seven added tests; matching fictional native events still return Unsupported.
- `package.blood`: 0.0.28 toolchain, empty caps and test caps. Do not introduce service grants for convenience.
- `oracle.py`, `recording_index.py`, `unified_catalog.py`: independently reviewed Python synthetic specification, not a native service.
- `preview/`: fictional local browser preview, not an installed native clipboard.
- `native/windows/`: actual C# Windows Forms bridge and qualification source. It is not the Blood runtime.

Keep typed evidence, sequence, expiry, retention, reference bindings and uncertainty custody aligned to the oracle. Reject invalid and denied observations without advancing the clocks or assigning a binding. Model native operations as explicitly unsupported or authorized typed adapters; do not read personal clipboard or media in synthetic tests. Use only reference metadata for Steam and Medal, not duplicate media files. Keep capture separately disabled by default; owner scoped consent, durable retention and platform receipts are separate acceptance.

Before allowing any native Blood adapter, demonstrate the smallest pure model parity, exact package and dependency identity, isolated VM and native tests, explicit FFI approval and cleanup (native downloaded code inherits its caller's privileges), then an actual supported OS entry point on each intended target. Avoid logging personal content, private system details, tokens, clipboard payloads or real recording paths. Use supported platform protected storage rather than unaudited upstream crypto. An isolated source or UI fixture cannot prove an OS integration.

Historical verification: Linux passed the offline compiler check, 12 VM tests (5 original plus 7 adapter) and 3 independent additional controls. The separately tracked Python suite has 74 tests, the browser fixture 11 source checks and 22 actual browser controls. Those counts are distinct. Windows Blood VM, native Blood UI, parity with the oracle and actual runtime integration are open. See [development history](DEVELOPMENT_HISTORY.md) and [draft workflow](DEVELOPMENT_WORKFLOW.md).
