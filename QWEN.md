# Qwen 4 35B implementation guide

Use the exact reviewed A6 Python reducer as the behavior reference. Validate detached event type, enabled state, privacy, current grant or receipt, sequence and monotonic time before checking shared reference bindings. Invalid, denied and stale events do not advance time, prune or reserve. Valid held observations may advance both clocks and prune retained metadata without assigning a new lifetime binding. Preserve expired bindings and recheck equivalence against retained metadata.

Run the 74 tracked synthetic tests after each change. The additional independent controls are reported in README. Preserve the reviewed Blood source, package and adapter. Linux Blood 0.0.28 offline checks and 12 VM tests passed; Windows exFAT database lock refused the VM tests. Native receipt verification, durable reference custody, protected owner controls and real adapters require separate implementation and acceptance. Do not read real clipboard or media in source tests.

Use `preview/index.html` and `preview/test-preview.cjs` as the local interface fixture. The preview is not a native installer.

For the reviewed native Windows bridge, read [A2 instructions](native/windows/README.md) and its exact manifest. Preserve marker ordering, bounded file drop parsing and opt in capture. A successful local install is a separate milestone from live clipboard or shortcut acceptance.

Use [capture A3](native/windows/capture/README.md) and [durable A3](native/windows/durable/README.md) exact manifests for separate source integration. Keep default session only, root loss/census gates and immutable consent; use exact fictional controls before native mounting. Do not claim source tests establish native effects.

Review the mounted capture A2 controller and exact normal upgrade in native/windows/README.md. Preserve root quarantine on uncertain cleanup and no automatic watcher or real media tests.

## Compact Windows review A1.6

Use [compact source and verification](native/windows/COMPACT_UI_A16.md) and its dedicated source review manifest. Preserve the existing runtime permissions, session history, exact prior binary and matching release metadata. Review actual isolated native UI, then verify current physical shortcut and clipboard behavior independently. Do not treat the existing previous installer as a candidate installer or mark source review as native completion.


## Windows release 0.1.2.0

Use [exact package instructions](native/windows/RELEASE_0120.md) and current manifest; preserve previous 0.1.1.4 rollback. Test startup preference and physical Win+V separately, with owner scope and no uncertain replay. Do not substitute source or synthetic results for native acceptance.
