# Qwen 4 35B implementation guide

Use the exact reviewed A6 Python reducer as the behavior reference. Validate detached event type, enabled state, privacy, current grant or receipt, sequence and monotonic time before checking shared reference bindings. Invalid, denied and stale events do not advance time, prune or reserve. Valid held observations may advance both clocks and prune retained metadata without assigning a new lifetime binding. Preserve expired bindings and recheck equivalence against retained metadata.

Run the 74 tracked synthetic tests after each change. The additional independent controls are reported in README. Preserve both Blood files and do not claim they compile until the exact compiler and isolated tests verify them. Native receipt verification, durable reference custody, protected owner controls and real adapters require separate implementation and acceptance. Do not read real clipboard or media in source tests.
