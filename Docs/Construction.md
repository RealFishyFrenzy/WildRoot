# Wilderness construction

Implemented content: wooden wall, fence, floor, door, gate and roof; stone wall and floor; unbreakable hammer. SampleScene's explicit hand-crafting catalog contains all eight pieces and a hammer recipe. Existing catalog entries and starting inventory are preserved.

## Controls

- Select a crafted piece in the hotbar, then left-click a green cell to build. Red means invalid. Placement consumes exactly one item from that selected slot.
- R rotates the selected door/gate orientation between east–west and north–south. Placement notifications show the orientation.
- E (or the existing right-click interaction) opens/closes the doorway ahead. A doorway cannot close over the player, an animal, or a solid collider. Open doorways retain a trigger for interaction.
- Equip a hammer and left-click the red-highlighted piece to dismantle. G cycles the exact target layer: Structure → Roof → Floor → Structure. Floors and hidden roofs remain targetable without colliders.
- H toggles manual roof hiding. In automatic mode, all roofs become translucent while the player stands under any roof, and become opaque after leaving coverage.
- All controls pass through the existing PlayerActions/menu gate. World placement and dismantling also stop at timeScale zero.

## Rules and configuration

All pieces use one world-grid cell. Floor, Structure and Roof occupancy are independent. One piece per layer per cell is allowed; floors may be laid under the player or an existing structure. Structures reject player overlap and non-construction obstacles. Roofs occupy overhead space and can be placed only in enclosed interior cells on permitted terrain. They do not cover the perimeter wall cells.

Walls (wood/stone) connect to each other and to wooden doors. Fences connect to fences/gates. Doorway connection sockets follow the chosen orientation. Four neighbor bits are North=1, East=2, South=4, West=8; 16 sprite variants cover every combination. Changes refresh registered views.

Walls and closed wooden doors seal rooms using four-neighbor grid flood fill. Fences, gates, floors and roofs do not seal rooms. Opening a door or removing a wall invalidates enclosure/protection immediately; already-placed roofs stay in place and can always be recovered. Flood fill is bounded to 4,096 visited interior cells per connected space to avoid unbounded work; larger spaces conservatively fail enclosure checks. Distant buildings do not invalidate smaller rooms.

Preliminary recipes each produce one item:

| Item | Cost |
| --- | --- |
| Wooden wall | 3 wood |
| Wooden fence | 2 wood |
| Wooden floor | 2 wood |
| Wooden door | 4 wood |
| Wooden gate | 3 wood |
| Stone wall | 4 stone |
| Stone floor | 3 stone |
| Wooden roof | 2 wood |
| Hammer | 2 wood + 2 stone |

Costs are Inspector-editable first-pass values, not playtested balance. Construction stacks cap at 99. Dismantling returns the original construction item (not ingredients), with the existing WorldItemDrop prefab used if no inventory space is available. If recovery fails, the piece remains intact. The hammer is unbreakable regardless of accidental durability settings.

SampleScene has ConstructionPlacement on the existing player, distance 3, obstacle mask Default/Interactable, preview sorting order 100, and the existing pickup prefab. Dismantling uses PlayerInteraction's existing range. Ground renders at -100, floors at -1, structures at 5, roofs at 30, and previews at 100.

## Code map

- ConstructionItem: reusable item data, kind, layer, terrain permission, sprites and prefab.
- ConstructionCells: authoritative reservations/records, connectivity, enclosure cache and coverage.
- ConstructionRecord: serializable snapshot shape (cell, layer, item reference, open state and orientation). Snapshot returns copies. Future save/load must map item references to persistent IDs; no persistence is implemented here.
- WorldGrid: coordinates, runtime instance lookup, roof visibility, HasRoof and IsProtected world-position queries. HasRoof means physical coverage; IsProtected additionally requires current enclosure.
- PlacedConstruction / ConstructionRecovery: ownership, original-item recovery, occupancy release and duplicate-recovery protection.
- ConstructionView: sprite connections, door interaction/physics and roof fade.
- ConstructionPlacement / PlayerActions / PlayerInteraction: previews, placement, exact-layer targeting and existing input/interaction integration.

## Artwork and reproducibility

60 production PNGs live in Assets/Art/Construction. These are 16×16 RGBA images with a shared 13-color palette, binary transparency, point filtering, no mipmaps and no texture compression. Icons reuse the corresponding piece sprites; hammer has its own icon. Existing unrelated art was not replaced.

The built-in imagegen tool generated the source sheet in Tools/ConstructionSource.png. Export processing samples each cell onto the existing 16px grid, normalizes its palette/alpha, and extracts connection arms into deterministic masks. It does not use vector stand-ins. Docs/ConstructionSprites.png is a nearest-neighbor contact sheet inspected outside Unity; it is not proof of in-game appearance.

Prompt: transparent 4×4 pixel-art construction atlas for a top-down wilderness game; 16×16 logical pixels per cell; muted brown timber and cool gray stone with dark outlines; no gradients, antialiasing, labels or perspective skew. Rows: timber/fence/stone four-way crosses and timber floor; stone floor/shingle roof/horizontal door closed/open; vertical door closed/open and horizontal gate closed/open; vertical gate closed/open, hammer and plank icon.

Tools/BuildConstructionContent.ps1 -SourceAtlas Tools/ConstructionSource.png reproduces construction content and preserves existing GUIDs. It intentionally configures construction assets and scene catalog/wiring; run only when those files are saved and ready for regeneration. Tools/ValidateConstructionContent.ps1 validates references, scene IDs, catalog entries, sprite dimensions/palette/alpha and importer settings.

## Verification and Unity acceptance

Standalone tests exercise actual inventory/crafting/recovery/occupancy/connection/room code with Unity-boundary stubs. They cannot prove rendering, collision queries, Unity imports or gameplay input. All three existing regression executables and full standalone script compilation were run. Static content validation resolves construction GUID/fileID references, checks scene local IDs and validates all 60 PNGs.

There was no Unity automation connection available for this task, so neither Play Mode nor Editor import/rendering was verified. Open the updated saved SampleScene after assets import; do not overwrite it from an older unsaved Editor copy.

Manual acceptance:
1. Craft each of the eight pieces and hammer; verify icon, recipe cost, stack count and hotbar refresh.
2. Place all 16 connection shapes for wood wall, stone wall and fence; remove neighbors and verify immediate sprite updates. Check mixed wood/stone walls and both doorway orientations.
3. Stack floor/structure/roof where compatible. Use G to recover only the selected layer, including invisible roofs. Rebuild immediately in the released cell.
4. Form a room with a closed door; roof interior cells, enter/leave coverage, use H, open the door and confirm new roof placement is rejected until closed. Remove a wall, confirm existing roofs remain recoverable.
5. Open/close doors and gates from both sides. Attempt closure over player/animal/solid obstacle and verify no trapping. Test trigger interaction after opening.
6. Fill inventory; dismantle and collect exactly one recovered item. Rapid-click, change hotbar slots, and test failed recovery with the drop reference temporarily absent.
7. Test invalid terrain, distance limits, existing resource obstacles, adjacent cells, floor under player, menu blocking, Escape, timeScale pause, and existing fishing/net/catching/crafting controls.

Known limits: square one-cell pieces, four-way connections, full-cell structure collision, bounded room search, global automatic roof translucency, no automatic roof fill/removal, and no persistence or structural collapse. Recipe balance and art integration still need in-game acceptance.
