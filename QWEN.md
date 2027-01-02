# Qwen 4 35B implementation guide

Use the exact reviewed A6 Python reducer as the behavior reference. Validate detached event type, enabled state, privacy, current grant or receipt, sequence and monotonic time before checking shared reference bindings. Invalid, denied and stale events do not advance time, prune or reserve. Valid held observations may advance both clocks and prune retained metadata without assigning a new lifetime binding. Preserve expired bindings and recheck equivalence against retained metadata.

Run the 74 tracked synthetic tests after each change. The additional independent controls are reported in README. Preserve the reviewed Blood source, package and adapter. Linux Blood 0.0.28 offline checks and 12 VM tests passed; Windows exFAT database lock refused the VM tests. Native receipt verification, durable reference custody, protected owner controls and real adapters require separate implementation and acceptance. Do not read real clipboard or media in source tests.

Use `preview/index.html` and `preview/test-preview.cjs` as the local interface fixture. The preview is not a native installer.

For the reviewed native Windows bridge, read [A2 instructions](native/windows/README.md) and its exact manifest. Preserve marker ordering, bounded file drop parsing and opt in capture. A successful local install is a separate milestone from live clipboard or shortcut acceptance.

Use [capture A3](native/windows/capture/README.md) and [durable A3](native/windows/durable/README.md) exact manifests for separate source integration. Keep default session only, root loss/census gates and immutable consent; use exact fictional controls before native mounting. Do not claim source tests establish native effects.

Review the mounted capture A2 controller and exact normal upgrade in native/windows/README.md. Preserve root quarantine on uncertain cleanup and no automatic watcher or real media tests.

## Exact version selection before native acceptance

Use the [version selector](README.md#choose-the-right-version) and the [pinned prerelease instructions](https://github.com/PurpleIndustriesAI/Bloody_Clipboard/blob/42c6b51c70ac1b89360864bca7c04c5cdefb9e7a/native/windows/RELEASE_0120.md). Verify the archive, all member hashes, candidate PE, owning Windows account and actual installed or absent preimage. Use the version matching fresh installer or exact prior 0.1.1.4 upgrade route only. Keep recovery and shortcut custody separate. Do not infer current host state or retry an uncertain replacement. Preserve normal Windows trust checks and keep installation, launch and physical acceptance separate.
