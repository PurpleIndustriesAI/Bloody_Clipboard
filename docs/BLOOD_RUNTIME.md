# Blood runtime source checkpoint

Astra source implementation and independent review, exact served model version unavailable. Reviewed December 31, 2026 UTC.

Bloody Clipboard includes a pure Blood 0.0.28 metadata history experiment and a disabled default synthetic adapter gate. The Python A6 specification remains the separately reviewed reference for unified clipboard and media metadata, retention and lifetime reference bindings. Blood parity with that specification and native integration remain pending.

## Verified compiler and test scope

Use the official [Blood v0.0.28 release](https://github.com/anomalyco/blood/releases/tag/v0.0.28). The Linux x86_64 compiler archive SHA256 is `6722f48ec0407017595c0539682077132385607710f1657e3766884a6483365b`. The extracted compiler executable SHA256 is `988ce52183d0709b86602a9cc49d8a83282b25a636c196c384806868568cba10`. Verify these identities and the release provenance before use. The compiler itself is not distributed here.

With an isolated offline compiler database, the original history suite passed five VM tests. The adapter package passed twelve VM tests, including the same five original and seven new adapter tests, and source checking passed. Independent review separately passed three additional synthetic controls. These are Linux VM source checks, not a native app build or clipboard acceptance.

The Windows 0.0.28 compiler was identified separately. A prior exFAT compiler database locking attempt returned EINVAL before VM execution. Windows VM acceptance remains pending on a suitable isolated filesystem. Do not treat the Linux result as Windows acceptance. macOS compiler and native platform verification are also pending.

See the official [package guide](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/packages.md) and [FFI guide](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/docs/guide/ffi.md). The [UI package](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/pkg/ui/README.md) and [desktop package](https://raw.githubusercontent.com/anomalyco/blood/v0.0.28/pkg/ui/desktop/README.md) have platform limitations. The desktop Linux shim is unsupported and Windows UI is experimental; no GUI or FFI is linked in this package.

## Adapter boundary

Policy defaults disabled. The pure gate checks fictional owner, session, device, caller, generation, expiry, ordinary privacy, receipt flag, active and consumed sequence, and monotonic observation time. Even a matching native event returns Unsupported. MetadataOnly is not a capture, a verified native receipt, a permission, or a durable operation.

There is no native clipboard read, paste, file dereference, persistent grant, protected issuer, operating system permission change or automatic collection. Real native adapters require separate protected owner authorization, platform receipt and durable custody, bounded format and truncation tests, and actual device acceptance. Do not use experimental compiler cryptography or TLS as production security evidence.

## Qwen 4 35B maintenance

Keep package capabilities and test capabilities empty. Preserve the original history fixtures and the adapter's explicit unsupported native lane. Run the source check and twelve VM tests in an isolated offline compiler database. Never report source tests as native capture or permission verification. Keep the Python A6 contract separate until actual parity tests pass.

Rollback removes the added package manifest, adapter source, adapter tests and this document only; the original history sources remain unchanged.
