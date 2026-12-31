# Proposed development workflow

Status: draft, pending independent documentation review and explicit owner acceptance of the actual compact native Clipboard UI. This is not the final approved workflow and does not authorize releases, installations or new permissions. Author: Astra (OpenAI assistant, exact served model revision unavailable).

## Intake

Assign one issue ID with user objective, target OS, exact source/base revision, expected visible behavior, current observed result, owner, tags, next action and dependent jobs. Preserve exact source prompts and screenshots only in the private authorized record. Public records contain sanitized technical facts. For a visual job capture requirements, reference and measurable constraints before coding.

## Reproduce and qualify

- Use an isolated project workspace on an approved healthy filesystem. Record available capacity and compiler, toolchain, model and source identities. Keep existing applications and owner data untouched.
- Reproduce the original defect against the exact version. Add a test that fails before the change. For interface issues also capture actual native rendering using fictional fixture data, actual DPI and dimensions; source assertions cannot substitute for visual inspection.
- Implement the smallest correction. For Blood use the [Blood guide](BLOOD_DEVELOPER_GUIDE.md); keep the Python oracle and native C# bridge boundaries intact. Avoid unreviewed permission or storage changes.
- Independently review the exact patch, preimages, postimages, hashes and rollback. Verify changed files are read back and only intended paths changed. Retest the original regression and all relevant prior controls.
- Test actual native layout, search label, overflow text, controls and interactions at both 420 × 480 and 360 × 400 logical dimensions; measure each header child's actual bounds relative to its parent and neighboring rows. Require visible pixel/text readability as well as nonclipped geometry. No hidden debugging captions, blank names or unreadable contrast. Verify taskbar absence, notification area icon and popup dismissal, preserving owned menu and dialog interactions. Verify focus behavior through an isolated allowed route.
- Measure outcome, resource usage and duration with the same fixture and oracle before/after. Do not claim that a result derived from source analysis is measured native improvement.

## Release and deploy

Only reviewed source and qualified artifacts enter the normal release path. Keep exact manifest, build identity, checksum and previous version rollback. Verify compatibility, owner authorization, a controlled install and actual entry point on the intended system. For ordinary clipboard acceptance use harmless explicit fixtures, not private history. Keep capture opt in and separate from shortcut state; never inject keys or bypass restrictions in games or secure contexts.

Use the native installed version to confirm the requested behavior, read the postcondition back and preserve evidence. Stop if an uncertain operation may have changed state; inspect the original result and do not replay it. Confirm removal and recovery procedures without losing history or unrelated settings. In particular, Start must not open during accepted ordinary desktop Win+V replacement and must continue to work normally when replacement is disabled.

Report exact source, build, package, install and verified milestones separately. Keep failures open; at the next authorized review, advance the smallest actionable correction and preserve the ledger. No additional schedule is implied. Do not claim a complete native app from a compiled preview.

## Compact UI review checklist

| Gate | Required observation | Current |
|---|---|---|
| Geometry | Real compact window 420 × 480 logical at verified DPI | Isolated fixture measured; owner acceptance pending |
| Header | Small title, no subtitle, centered readable Search on same title row and visible More | A1.5 clipping correction preliminary; 0.1.1.9 owner rejected same title row search placement. Correction and owner approval pending |
| Theme | Neutral charcoal, restrained lavender accent, legible native dark controls | Partial fixture observation |
| Content | Ordinary text, image, file history; recent Steam and Medal groups with filters; references not copies | Fictional groups only; actual media acceptance pending |
| Window behavior | Tray icon, no taskbar, outside dismissal, owned menu/dialog remains usable | Fixture and real shell verification remain separate |
| Shortcut | Correct ordinary physical Win+V without Start; disable restores OS behavior | Partial failure, open |
| Privacy and safety | Owner enabled capture, scoped references and protected retention, no private content in tests | Real capture and protected history separate |
| Approval | Actual owner likes the native rendering | Pending |
| Modular Parts | Incorporate only the approved visual design | Blocked until approval |

## Accountability and receipts

For each attempt record stable job and attempt ID, category and tags, expected result, observed result, source/patch/package hashes, compiler and model attribution, test count and duration, actual deployment status, independent reviewer, rollback, owner acceptance and next action. A result is complete only when its agreed acceptance passes on the intended system. Source implementation, independent review, native test, release and deployment are distinct responsibilities and their model attribution must stay separate. Unknown details stay unknown.

At final owner acceptance, audit missed requirements and visual results against this draft. Consolidate the parts that actually worked into the final approved workflow, add an enforceable visual and behavior gate and only then propagate to Modular Parts. Keep earlier evidence intact.
