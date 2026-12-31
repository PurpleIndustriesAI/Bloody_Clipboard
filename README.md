# Bloody_Clipboard
Bloody Clipboard: Blood-based clipboard history and media reference project

## A6 source preview

An original experimental clipboard history and media reference metadata reducer. It separates clipboard metadata from Steam and Medal media references, applies retention and capacity controls, and checks scoped evidence before querying the shared reference namespace.

The Python implementation is an executable synthetic specification. The Blood 0.0.28 experiment and its fixtures are included for review; compilation and interoperability have not been verified.

### Run the synthetic tests

From the repository root:

```sh
python -B -m unittest discover -q
```

The A6 source suite passed 74 tests. An independent source review also passed six additional fictional controls covering admission order, expiry boundary, reference custody and expired equivalence. Those six controls were separate from the tracked suite. No real clipboard, Steam, Medal, file, or network operations are performed by these fixtures.

### Scope and limitations

The current reducer models owner policy, typed capture evidence, monotonic observation time, bounded retained metadata, and lifetime reference bindings. It does not implement native clipboard capture, file or media deletion, actual owner permission verification, system integration, encrypted object storage, durable state across process restarts, or a working Blood runtime. Retention removes metadata only, never the source object or its lifetime handle binding.

The public repository does not currently provide a software license. No additional redistribution license is granted by this preview.

See QWEN.md, WIKI.md, MIND_MAP.md and CATALOG.json for implementation and review guidance.

Source authorship: Astra and OpenAI assistant workers, exact served model variants unavailable. Source review and synthetic execution: independent Astra worker, exact served model variant unavailable. Review date: December 31, 2026 UTC.
