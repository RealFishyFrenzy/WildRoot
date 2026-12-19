# Autonomous development roadmap

Baseline: v0.0.4 plus committed fishing/UI work and the current uncommitted construction implementation. Preserve all current user work and asset GUIDs. No automatic commits/pushes.

## Current pass: movement, doorways and construction polish

1. In progress — diagnose player footprint and door closure with actual Unity validation where available; introduce a smaller feet collider, stable movement, precise obstruction classification and targeting.
2. Planned — connected-roof/building visibility, useful sprite previews, deliberate continuous building, consistent short-range actions, better construction feedback.
3. Planned — new 32px construction art with richer material detail, consistent import scale and review sheets; preserve existing good non-construction artwork.
4. Planned — focused reliability improvements to the existing inventory/tool/pickup loop as findings warrant, not unrelated feature expansion.
5. Planned — regression/compilation/content validation, Unity smoke checks, updated acceptance notes and remaining backlog.

## Deferred until foundations are verified

- Save/load integration: stable content IDs and versioned world records before broad persistence.
- Farming and deeper animal care: build a coherent daily loop, not isolated prototypes.
- NPC memory/schedules/relationships: shared time and persistent world state first.
- Large visual replacement outside construction: only when targeted improvements prove useful in-game.

Progress and evidence are recorded in DevelopmentProgress.md. This list is a working sequence, not a release promise.
