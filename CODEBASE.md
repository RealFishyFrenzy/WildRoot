# WildRoot developer reference

This is a static map of the working tree, including local changes and untracked content. The runtime entry point is [SampleScene](Assets/Scenes/SampleScene.unity). Serialized assignments below come from scene and prefab YAML resolved through asset GUIDs. Runtime behavior comes from C# inspection. No Play Mode or test pass is implied.

[Scene](#scene-map) · [Input](#input-and-control-flow) · [Inventory](#inventory-and-tools) · [Recipes](#crafting-and-processing) · [Construction](#construction) · [Animals](#animals-and-fishing) · [Currency](#currency) · [Prefabs](#prefabs) · [Tests](#verification) · [Script index](#script-index)

## Architecture and directories

Unity **6000.5.0f1**, 2D physics, Tilemaps, URP 17.5.0, uGUI 2.5.0, TMP and Input System 1.19.0. See [version](ProjectSettings/ProjectVersion.txt), [manifest](Packages/manifest.json) and [build scenes](ProjectSettings/EditorBuildSettings.asset).

| Location | Role |
|---|---|
| `Assets/Scripts/` | Gameplay and UI in the default runtime assembly. Folder names organize global types. Fishing and currency live directly at this level. |
| `Assets/Editor/` | Editor menu tools, outside player code. |
| `Assets/Scenes/` | SampleScene is the only enabled build scene. `Assets/_Recovery/0.unity` and `Assets/Settings/Scenes/URP2DSceneTemplate.unity` are outside the build list. |
| `Assets/Data/` | Shared ScriptableObject assets. Keep references and their .meta GUIDs together. |
| `Assets/Prefabs/`, `Assets/Art/`, `Assets/Tiles/` | Reusable objects, sprites and tile assets. `Assets/TextMesh Pro/` and `Assets/Settings/` contain support assets. |
| `Packages/`, `ProjectSettings/` | Package dependencies, input, layer names, build and engine configuration. |
| `Tests/`, `Docs/` | Standalone .NET harnesses and design/status material. Check source and serialized content before relying on roadmap entries. |
| `Library/`, `Temp/` | Generated imports and build/test output. |

The scene wires MonoBehaviours by Inspector reference, static `Instance` access and occasional object searches. There is no central bootstrap assembling every service. The player owns item slots, animal storage, movement and action routing. World objects implement interaction contracts or receive tool hits. Plain C# types handle time, transactions, menu state and construction records. UI reads those owners and observes changes.

**Communication paths**

- `PlayerActions → Hotbar → PlayerInventory` resolves the selected slot. Inventory changes refresh HotbarUI, open InventoryUI and observing HandCraftingMenuState. Its own `Changed` drives crafting presentation.
- `GameClockState → GameClock → TimeHUD / Animal / AnimalInfoUI` distributes scaled time. Animal storage changes travel separately over `AnimalInventory.Changed`.
- `WorldGrid → ConstructionCells.Changed → ConstructionView` updates placed pieces. The grid also maps cells and layers to live PlacedConstruction components.
- `GameplayNotifications.Show(message, repeatKey) → Posted → GameplayFeedbackUI → NotificationFeed` handles explicit messages. Console logs do not automatically appear there. The same overlay queries PlayerInteraction for prompts.

## Scene map

Paths below start at the scene root. The table groups repeated widgets and omits decorative children.

| Hierarchy | Components and assignments |
|---|---|
| `Player` | Rigidbody2D, BoxCollider2D, SpriteRenderer, PlayerMovement (speed 5), PlayerController, PlayerActions, PlayerInteraction, Hotbar, PlayerInventory, AnimalInventory, GameplayFeedbackUI, ConstructionPlacement. Interaction distance 1, radius 0.5, mask 64 (Interactable). Placement distance 3, mask 65 (Default and Interactable), recovery drop assigned. |
| `Main Camera` | Camera, AudioListener, CameraFollow targeting Player, smoothing 8. Mouse conversion uses `Camera.main`. |
| `-Manager-/WorldGrid`, `TerrainManager`, `TerrainToolSystem` | WorldGrid uses cell size 1. TerrainManager references ground and grass/sand/water tiles. TerrainToolSystem references sand, dirt and the pickup prefab. |
| `-Manager-/TimeManager`, `FishingManager` | GameClock starts at 06:00 with 25 real minutes per day at normal scale. FishingSystem references bobber, player movement and animal storage. |
| `-Manager-/InventoryUI` | InventoryUI and PlayerMenuUI share the scene menu, 20 slot widgets, hand catalog and crafting view. |
| `-Manager-/NetManager`, `AnimalInfoUI`, `EnclosureUI`, `DialogueManager` | NetUI, AnimalInfoUI, EnclosureUI and DialogueManager control separate panels. Net and enclosure reference the player's AnimalInventory. |
| `-UI-/Canvas` | HotbarUI, TimeHUD, Player Menu (initially inactive), NetUIPanel, AnimalInfoPanel, EnclosurePanel and DialoguePanel. Player Page contains Inventory Region/InventoryPanel/SlotGrid/Slot01–20 (InventorySlotUI) and Net Region (NetStorageListUI). Crafting Page has HandCraftingMenuUI. Settings Page is present. |
| `-UI-/EventSystem` | EventSystem with InputSystemUIInputModule for UI events. |
| `-Environment-/Grid/GroundTilemap` | Tilemap and TilemapRenderer. The scene grid and logical WorldGrid have separate responsibilities. |
| `-Environment-/-TeleportPads-/CaveEnterance` and `CaveExit` | BoxCollider2D, SpriteRenderer and AreaTransition teleport the player to assigned transforms within this scene. Preserve the serialized spelling. |
| `-Environment-/-CaveNodeSpawner/Square` | BoxCollider2D and CaveResourceSpawner with rock, coal, iron and cobalt prefabs, maxNodes 60, maxSpawnAttempts 100, spacing 1.25, empty blocked-zone list. |
| `-ResourceNodes-` | Scene instances of Tree, RockNode, DirtClump, SandClump, CoalNode and IronNode. |
| `-FishingZones-/Square` | BoxCollider2D and FishingZone referencing PondFishPool. |
| `-Animals & Enclosures-` | Mr. Bob Animal instance and TankPlaceholderTest with SpriteRenderer, BoxCollider2D, AnimalPlacementZone (Tank) and AnimalEnclosure (“Test Tank”, capacity 10). |
| `-Stations-/FurnaceTest` | SpriteRenderer, BoxCollider2D and Furnace with three assigned processing recipes. |
| `-Debug- Disable when public/DebugTreeSpawner` | DebugTreeSpawner with Tree prefab. Adds DebugResourceRefresh in debug builds. |

## Input and control flow

Both input backends are enabled. Gameplay polls `UnityEngine.Input`. See [legacy axes](ProjectSettings/InputManager.asset). PlayerActions runs at execution order −100. Its early returns determine priority.

| Input | Result |
|---|---|
| WASD / arrows | PlayerMovement normalizes raw Horizontal/Vertical, retains last nonzero FacingDirection and moves via Rigidbody2D.MovePosition in FixedUpdate. |
| Escape | Before the gameplay gate, close animal info, cancel an open net, close inventory or open inventory if enabled, in that order. |
| 1–9, 0 / wheel | Hotbar selects among the first ten inventory slots. Leaving the net cancels placement. |
| E | TryInteract uses ResolveTarget. A door in the facing grid cell gets priority, including an open door. Otherwise one OverlapCircle hit on the interaction mask must carry IInteractable. |
| H / G / R | Toggle hidden/automatic roofs, cycle dismantling layer with hammer, rotate selected door or gate. Construction input checks pause and UI hover. |
| Right click | Equipped net toggles its dedicated view. Otherwise inspect an animal under the cursor or fall back to facing interaction. An open net also accepts cancellation while controls are blocked. |
| Left click | Pending animal placement first, then selected item. Hammer, construction and fishing have dedicated branches. Other uses try overlapping targets, then terrain for tools. Gameplay mouse actions skip UI hits. |
| Dialogue E / left click | After the opening frame, reveal responses or close a terminal node. Buttons follow response links. |
| Tab / T / L | Guide log only / spawn tree at pointer / debug-build resource refresh. T and L are handled separately by DebugTreeSpawner. |

`PlayerController.ControlsEnabled` combines an explicit flag, current-frame block and inventory/net visibility. Dialogue sets the flag. Menu transitions use `BlockControlsForCurrentFrame()` to prevent click-through. Fishing locks movement independently so reeling still works. Opening a menu does not itself stop the clock. Animal info and enclosure visibility are absent from the central gate.

## Inventory and tools

`PlayerInventory.Slots` holds 20 serialized InventorySlot objects here. Starting contents in order are BronzePickaxe, BronzeAxe, BronzeShovel, Net, FishingPole, FishFood ×10 and Wood ×999. The hotbar indexes the same objects. Animal storage and money are separate.

- Item equality uses the **asset reference**. `GetQuantity` totals matching stacks. `HasItem` checks a positive request. `AddItem` plans a complete addition on copies. `AddItemPartial` returns the amount accepted, filling compatible stacks before empty slots. WorldItemDrop subtracts that amount and retries on trigger stay.
- `RemoveItem` checks the total then consumes from the end. `TryConsumeFromSlot` checks index, expected definition and quantity for placement. `TryMoveOrSwap` transfers whole contents including per-copy state. Commits preserve slot objects and signal `Changed`. Avoid direct writes through the exposed array.
- Tools occupy one slot each. `InventorySlot.ToolState` lazily creates a ToolInstance or replaces a mismatched definition. PlayerActions captures it before use. `RecordToolUse` matches by reference, charges successful gathering actions and clears a broken tool. A stale comment in PlayerActions describes disabled tools. The inventory implementation clears the slot on break.
- Bronze gathering tools have power 1 and are unbreakable. Iron has power 2 and 128 durability, cobalt 3 and 232. Both spend one per successful use. The hammer is always unbreakable. Tier alone does not determine stats.
- `ToolItem.Use` searches parents for ToolTarget. Wrong tools fail. Underpowered strikes stop terrain fallback without charging wear. Valid damage scales as 1.75 raised to the power surplus (exponent capped at 64). Targets guard against duplicate destruction. ResourceNode rolls each ResourceDrop and emits single-unit drops. Shoveling grass/sand also yields dirt/sand without changing the tile.
- `FoodItem.Use` looks for Animal on the target itself and calls Feed. Successful non-tool consumables go through RemoveItem. FishFood supplies 10 food. A valid animal can accept the use even when already full.

## Crafting and processing

CraftingSystem.TryGetIngredients validates the recipe, combines repeated item references and rejects overflow. CanCraft and TryCraft delegate to PlayerInventory.CanExchange and TryExchange. The plan removes ingredients **before** testing output capacity, so a newly freed slot can hold the result. Only a complete plan commits.

The hand menu filters and deduplicates its assigned catalog by RecipeContext.HandCrafting. The editor has an AssetDatabase fallback for an empty catalog. Assign recipes explicitly for builds. Furnace.Interact matches the held definition against ingredient zero in its own list. The shared crafting code and furnace do not enforce a station context. Keep station lists curated.

| Catalog | Current costs per single output |
|---|---|
| Furnace | Glass costs 4 Sand, IronBar costs 5 RawIron, CobaltBar costs 5 RawCobalt. Each also consumes 1 Coal. |
| Hand tools | Iron or cobalt axe/pickaxe costs 5 corresponding bars plus 2 Wood. Shovel costs 3 bars plus 2 Wood. Hammer costs 2 Wood and 2 Stone. |
| Hand structures | Wooden wall 3, fence 2, floor 2, door 4, gate 3, roof 2 Wood respectively. Stone wall 4 and floor 3 Stone. |

## Construction

1. ConstructionPlacement uses WorldGrid.WorldToCell (floor division) and CellToWorldCenter for preview and placement. Validate checks active prefab, distance, allowed terrain and same-layer occupancy. Non-roofs require a player collider and configured obstacle mask. Structures cannot intersect the player. Floors can go under the player. Roofs require enclosure instead of a ground obstruction test.
2. TryPlace reserves (x, y, layer) before instantiation, initializes PlacedConstruction, rechecks selection and consumes one from that exact slot. Uncommitted attempts release and discard the spawn. ConfirmPlacement registers the live object and record, then binds or adds ConstructionView.
3. ConstructionCells separates reservations from registered records. Changes invalidate room results. ConnectionMask uses north, east, south, west in bit order. The 16 connected sprites use that mask. Doorway sprites use horizontal closed/open then vertical closed/open. Structure colliders are enabled and open doorways become triggers. Closing checks physical overlap via ConstructionObstruction.
4. Walls and closed wooden doors seal rooms. Fences and gates form a separate connection family and do not seal. The four-way flood fill rejects escape to the bounding edges and searches exceeding 4,096 visited cells. IsProtected requires enclosure and a roof. Opening a room leaves its roofs in place. Standing under a roof fades roof views to 15% alpha, and manual hiding sets zero.
5. TryDismantle looks up the selected layer and uses **interaction distance**, shorter than building range here. ConstructionRecovery attempts one inventory return, then a configured world drop. Failure retains the structure. Successful recovery releases occupancy and removes the object. Avoid destroying placed objects directly for player refunds.

## Animals and fishing

GameClock advances GameClockState with scaled delta time. Day numbering begins at 1. Each crossed minute emits MinuteChanged, followed at boundaries by HourChanged and DayChanged. TimeHUD formats a 12-hour display. Active Animal components track elapsed game minutes and apply AnimalData.CalculateFoodAfterElapsedHours. Feeding clamps food. Stored AnimalInstance records have no clock subscription, so food freezes in both net and enclosure.

- **Capture** — CatchableAnimal requires the net, checks space, disables Animal before taking a snapshot, restores it on failed insertion and destroys the world object after success. AnimalInstance carries the definition, name, food, health, age and sex. AnimalInventory has five places in this scene and rejects duplicate references.
- **Fishing** — FishingSystem requires Water plus a containing FishingZone with a FishPool. It snaps the bobber to the logical grid when available and locks movement. FishingBobber cycles a 2–6 second wait and a 1.5 second bite window. A second rod use reels in. Only a bite attempts a weighted catch. A valid catch starts at base food and health, age zero and a random male/female roll. StopFishing clears state and unlocks movement even after an unsuccessful reel.
- **Placement** — The player-menu net list inspects stored records. Right-clicking with a net builds/opens the separate placement list. Selecting closes that view while retaining the selected record. A world click first tries an enclosure, otherwise instantiates the definition prefab and calls LoadFromInstance. Removal from storage follows successful placement. EnclosureUI uses TryTakeFromEnclosure for the return path.

## Currency

[CurrencyManager.cs](Assets/Scripts/CurrencyManager.cs) implements a **per-component integer balance**. The serialized private field defaults to zero. No CurrencyManager attachment was found in project scenes or prefabs, and no other gameplay script calls it. There is no singleton, coin item, wallet HUD, purchase flow or persistence binding here.

| Public member | Contract |
|---|---|
| `int Balance` | Read-only view of the serialized balance. |
| `void AddMoney(int amount)` | Ignores zero and negative values. Adds a positive amount and notifies. |
| `bool CanAfford(int amount)` | True only for a positive amount at or below Balance. No mutation. |
| `bool SpendMoney(int amount)` | Returns false without mutation for invalid or unaffordable amounts. Otherwise subtracts, notifies and returns true. |
| `event Action<int> OnBalanceChanged` | Successful mutations log and emit the new total. There is no initial event. |

Inspector context commands `Test/Add 100 Coins` and `Test/Spend 50 Coins` call the same APIs. Failed test spending logs insufficient funds. There is no explicit addition overflow guard or validation of Inspector-assigned starting values.

For integration, assign a single intended owner and pass that reference to consumers. Read Balance when binding a display, then subscribe and unsubscribe with the view lifecycle. Use SpendMoney's result as the debit decision. For item purchases, coordinate delivery and debit with explicit failure handling and tests. TryExchange covers item transactions only. Two independent successful-looking UI checks cannot guarantee a combined transaction.

## ScriptableObject catalog

Paths in this table are relative to [Assets/Data](Assets/Data). Serializable nested entries live inside their owning asset.

| Definition | Data and current examples |
|---|---|
| ItemData | itemName, icon, stackable, maxStack, consumable and virtual Use. `Items/` contains Coal, CobaltBar, Dirt, Glass, IronBar, RawCobalt, RawIron, Sand, Stone and Wood. |
| ToolItem extends ItemData | Tool type, power, tier and durability configuration. `Items/Tools/` has bronze, iron and cobalt axes, pickaxes and shovels plus FishingPole, Net and Hammer. |
| FoodItem extends ItemData | Feeding value. `Items/Food/FishFood.asset`. |
| ConstructionItem extends ItemData | Kind, layer, structurePrefab, allowedTerrain and sprite arrays. `WoodenWall.asset` is at the data root. Seven other definitions are under `Construction/`. |
| CraftingRecipe | Name, context, CraftingIngredient array of item/amount pairs and output item/amount. `Recipes/` contains 15 hand and 3 furnace recipes. Some names overlap item names, e.g. `Recipes/CobaltBar.asset` outputs `Items/CobaltBar.asset`. |
| SpeciesData | Common/scientific names, average lifespan and adult size. `Animals/Species/Species-Goldfish.asset`. |
| AnimalData | Species, prefab, base hunger/health and hourly loss. `Animals/Definitions/Goldfish.asset` links Mr. Bob Animal, maxima 100/100, loss 5 per game hour. |
| FishPool | Weighted FishEntry list of AnimalData. `Fish/PondFishPool.asset` has Goldfish at weight 1. |
| DialogueNode | Speaker, text and DialogueResponse entries containing responseText and nextNode. No authored dialogue node found in this catalog. |

## Prefabs

All paths below are under [Assets/Prefabs](Assets/Prefabs). Names within grouped rows each have the `.prefab` suffix.

| Path or group | Role |
|---|---|
| `Items/WorldItemDrop.prefab` | SpriteRenderer, Rigidbody2D, CircleCollider2D and WorldItemDrop. Setup supplies the item and quantity for harvesting, digging and construction recovery. |
| `Resources/Tree.prefab` | Tree target with wood drops. |
| `Resources/RockNode.prefab`, `Resources/DirtClump.prefab`, `Resources/SandClump.prefab` | ResourceNode, BoxCollider2D and SpriteRenderer. RockNode uses the configurable drop implementation. The separate Rock class is not attached here. |
| `Resources/CoalNode Variant.prefab`, `Resources/IronNode Variant.prefab`, `Resources/CobaltNodePrefab Variant.prefab` | Coal and iron inherit RockNode. Cobalt inherits the coal variant. Check overrides before changing a base node. |
| `Animals/Mr. Bob Animal.prefab` | Animal and CatchableAnimal with a sprite and box collider. Shared by scene and Goldfish definition. |
| `BobberPrefab.prefab` | FishingBobber and SpriteRenderer for the timed bite cue. |
| `WoodenWall.prefab` and `Construction/` StoneFloor, StoneWall, WoodenDoor, WoodenFence, WoodenFloor, WoodenGate, WoodenRoof | SpriteRenderer and BoxCollider2D bases. Placement supplies runtime registration, view and recovery behavior. |
| `UI/DialogueResponseButton.prefab` | Button with a TMP text child instantiated per response. |
| `World/WorldTerrain.prefab` | Grid with Layer1 tilemap and renderer. SampleScene has its own GroundTilemap hierarchy. |

## Extension guide

| Change | Reuse and checks |
|---|---|
| Add a harvestable or tool | Reuse ResourceNode and ResourceDrop for configurable yields. Derive from ToolTarget for different hit behavior. Configure required type, minimum power and drop prefab. Keep wear in RecordToolUse. Verify wrong-tool, weak-tool, final-hit and full-bag cases. |
| Add an item or recipe | Reuse the canonical definition in drops, ingredients and results. Register a hand recipe in PlayerMenuUI or assign a station recipe to Furnace with its held input first. Exercise duplicate ingredients, capacity failure and a freed output slot. |
| Add a building piece | Configure ConstructionItem, art and prefab together. Review ConnectionFamily, SealsRoom, IsDoor and layer checks. Preserve enum integer values used by Unity. Route through TryPlace and TryDismantle, including rollback and full-bag fallback. |
| Add an interaction or modal | Put IInteractable and optionally IInteractionPrompt on the collider object on Interactable. Route actions through PlayerActions and reuse ResolveTarget for hints. Define close priority, focus and movement behavior. Pair event subscriptions with cleanup. |
| Add a creature | Link SpeciesData → AnimalData via the latter's species field, assign a prefab with Animal and catch support, and add weighted pool entries for fish. Round-trip every new individual field through both snapshot and restore, including net and enclosure transfers. |
| Add time effects or UI | Subscribe to the existing clock or state owner. Choose explicitly whether stored records should advance. Share AnimalPresentation, PlayerMenuLayout and WildRootUITheme. Check authored and generated layouts. |

## Known gaps and integration risks

- Settings contains a placeholder. Tab only logs. NPC can start a branching dialogue, but SampleScene has no NPC instance. The response manager and panel alone do not start a conversation.
- No construction save/load path accompanies ConstructionCells.Snapshot. No gameplay persistence layer was found for inventory, animals or currency. Animal age and health are carried as data. Hunger depletion does not implement aging, death or breeding.
- Ground release does not enforce Land/Water species compatibility. Ordinary pointer-based item use lacks the facing query's range limit. Shovel terrain drops do not exhaust tiles. Hoe and WateringCan enum entries have no dedicated gameplay path here.
- A cast locks movement until StopFishing. Switching slots does not call it. Re-select the rod and reel to release the lock. Missing bobber configuration can log a failure even though TryUseFishingRod returns true after calling StartFishing.
- The debug spawner is present. T is outside the debug-build condition. Review it before distribution. The test tank and furnace are scene fixtures.
- File/type mismatches are real paths in this checkout. `WolrdGrid.cs` defines WorldGrid, `CatachableAnimal.cs` defines CatchableAnimal and `ResourceClump.cs` defines ResourceNode. Serialized references exist. Verify component resolution in Unity before renaming and preserve .meta files.
- [Tests/README.md](Tests/README.md) references a status file absent from this checkout. Use the current suites and direct scene checks for validation.

## Verification

From the repository root with .NET 10, the documented checks are

```powershell
dotnet run --project Tests/InventoryLogic/InventoryLogic.csproj
dotnet run --project Tests/GameClock/GameClock.Tests.csproj
dotnet run --project Tests/AnimalHunger/AnimalHunger.Tests.csproj
dotnet build Tests/ScriptCompilation/ScriptCompilation.csproj --no-incremental --verbosity minimal
```

- [InventoryLogic](Tests/InventoryLogic) covers stacking, partial transfers, swaps, atomic crafting, notifications and the separate ToolTests, HandCraftingTests, ConstructionTests, ConstructionWorldTests and DismantlingTests.
- [GameClock](Tests/GameClock) exercises clock progression and boundaries. [AnimalHunger](Tests/AnimalHunger) exercises rates, feeding, lifecycle, capture, transfers and storage freeze. The inventory and hunger suites use Unity stubs.
- [ScriptCompilation](Tests/ScriptCompilation/ScriptCompilation.csproj) compiles runtime scripts against installed Unity and imported UI/TMP assemblies. It needs the editor DLLs and Library/ScriptAssemblies. Override UnityEditorDirectory if necessary. This cannot validate serialized references, actual physics or player builds.
- The editor menu **Tools/WildRoot/Run Construction Physics Checks** exercises doorway physics. **Apply Movement Polish** changes and saves the scene. It is a mutation command.
- No dedicated currency tests were found. Suggested cases from zero are failed spend, add 100, spend 50 twice, then reject 0, negative and over-balance amounts. Expect event totals 100, 50, 0. In Play Mode also check prompt/target agreement, menu click-through, pickups with partial space, door obstruction, hammer recovery, fishing unlock and stored animal inspection.

## Script index

Each link is relative to the repository root. Entries highlight the principal API or Unity callback and its responsibility. The primary type matches the filename unless identified separately.

### Assets/Editor

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Editor/WildRootPolishChecks.cs`](Assets/Editor/WildRootPolishChecks.cs) | Editor commands ApplyMovementPolish and RunPhysicsChecks. |

### Assets/Scripts

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/CurrencyManager.cs`](Assets/Scripts/CurrencyManager.cs) | Balance, AddMoney, CanAfford, SpendMoney and OnBalanceChanged. See Currency. |
| [`Assets/Scripts/FishingBobber.cs`](Assets/Scripts/FishingBobber.cs) | Timed motion and HasBite window. |
| [`Assets/Scripts/FishingSystem.cs`](Assets/Scripts/FishingSystem.cs) | Instance, IsFishing, ActiveFishPool, TryUseFishingRod and StopFishing coordinate cast, catch and movement. |
| [`Assets/Scripts/FishingZone.cs`](Assets/Scripts/FishingZone.cs) | Contains tests the collider at a point. FishPool supplies the catch list. |
| [`Assets/Scripts/FishPool.cs`](Assets/Scripts/FishPool.cs) | FishEntry pairs animal and weight. GetRandomFish samples valid positive weights. |

### Assets/Scripts/Animals

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Animals/Animal.cs`](Assets/Scripts/Animals/Animal.cs) | World stats, Species, Feed, GetAnimalInstance and LoadFromInstance. Observes clock minutes. |
| [`Assets/Scripts/Animals/AnimalData.cs`](Assets/Scripts/Animals/AnimalData.cs) | Species, prefab and base stats. CalculateFoodAfterElapsedHours applies hourly loss. |
| [`Assets/Scripts/Animals/AnimalInstance.cs`](Assets/Scripts/Animals/AnimalInstance.cs) | Serializable per-animal record with SpeciesName lookup. |
| [`Assets/Scripts/Animals/AnimalSex.cs`](Assets/Scripts/Animals/AnimalSex.cs) | Sex enum for individual records. |
| [`Assets/Scripts/Animals/CatachableAnimal.cs`](Assets/Scripts/Animals/CatachableAnimal.cs) | CatchableAnimal overrides UseTool for capture into storage. |
| [`Assets/Scripts/Animals/SpeciesData.cs`](Assets/Scripts/Animals/SpeciesData.cs) | Shared taxonomy, size and lifespan. |

### Assets/Scripts/Crafting

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Crafting/CraftingIngredient.cs`](Assets/Scripts/Crafting/CraftingIngredient.cs) | Serializable item and amount requirement. |
| [`Assets/Scripts/Crafting/CraftingRecipe.cs`](Assets/Scripts/Crafting/CraftingRecipe.cs) | Recipe definition including context, ingredients and result. |
| [`Assets/Scripts/Crafting/CraftingSystem.cs`](Assets/Scripts/Crafting/CraftingSystem.cs) | Static TryGetIngredients, CanCraft and TryCraft share validation and exchange. |
| [`Assets/Scripts/Crafting/HandCraftingMenuState.cs`](Assets/Scripts/Crafting/HandCraftingMenuState.cs) | Recipes, Selected, Select, GetIngredients, CanCraft and Craft. Observe/Dispose control Changed forwarding. HandCraftingIngredientState exposes Item, Required and Owned. |
| [`Assets/Scripts/Crafting/RecipeContext.cs`](Assets/Scripts/Crafting/RecipeContext.cs) | StationProcessing (0) and HandCrafting (1). |

### Assets/Scripts/Debug

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Debug/DebugResourceRefresh.cs`](Assets/Scripts/Debug/DebugResourceRefresh.cs) | Refresh restores captured resource templates and requests cave respawn without gathering rewards. |
| [`Assets/Scripts/Debug/DebugTreeSpawner.cs`](Assets/Scripts/Debug/DebugTreeSpawner.cs) | Polls tree spawn and development refresh shortcuts. |

### Assets/Scripts/Dialogue

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Dialogue/DialogueManager.cs`](Assets/Scripts/Dialogue/DialogueManager.cs) | Instance, StartDialogue and CloseDialogue manage panels, control flag and response buttons. |
| [`Assets/Scripts/Dialogue/DialogueNode.cs`](Assets/Scripts/Dialogue/DialogueNode.cs) | Branch content and response array. |
| [`Assets/Scripts/Dialogue/DialogueResponse.cs`](Assets/Scripts/Dialogue/DialogueResponse.cs) | Serializable label and optional nextNode link. |
| [`Assets/Scripts/Dialogue/NPC.cs`](Assets/Scripts/Dialogue/NPC.cs) | Interact passes startingDialogue to the manager. InteractionLabel is Talk. |

### Assets/Scripts/Enclosures

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Enclosures/AnimalEnclosure.cs`](Assets/Scripts/Enclosures/AnimalEnclosure.cs) | Animals, AnimalCapacity and EnclosureName. AddAnimal, RemoveAnimal and Interact manage contents and inspection. |
| [`Assets/Scripts/Enclosures/EnclosureUI.cs`](Assets/Scripts/Enclosures/EnclosureUI.cs) | Instance, Open and Close. Builds entries and routes withdrawal to storage. |

### Assets/Scripts/Inventory

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Inventory/AnimalInventory.cs`](Assets/Scripts/Inventory/AnimalInventory.cs) | Capacity, Count, HasSpace, Animals, Contains, AddAnimal, RemoveAnimal, TryTakeFromEnclosure and Changed. |
| [`Assets/Scripts/Inventory/HandCraftingMenuUI.cs`](Assets/Scripts/Inventory/HandCraftingMenuUI.cs) | Bind connects State to recipe cards and details. ClearSelection, Craft and CreatePage support navigation and layout. |
| [`Assets/Scripts/Inventory/Hotbar.cs`](Assets/Scripts/Inventory/Hotbar.cs) | HandleSelectionInput updates SelectedSlot. SelectedInventorySlot and SelectedItem read through inventory. |
| [`Assets/Scripts/Inventory/HotbarUI.cs`](Assets/Scripts/Inventory/HotbarUI.cs) | Refresh renders selection, quantity, icon and durability. Observes inventory changes. |
| [`Assets/Scripts/Inventory/InventorySlot.cs`](Assets/Scripts/Inventory/InventorySlot.cs) | Item reference, quantity, lazy ToolState, IsEmpty, CopyContentsFrom and Clear. |
| [`Assets/Scripts/Inventory/InventorySlotUI.cs`](Assets/Scripts/Inventory/InventorySlotUI.cs) | Bind and OnPointerClick route selection. SetSlot, SetSelected and Clear render a cell. |
| [`Assets/Scripts/Inventory/InventoryUI.cs`](Assets/Scripts/Inventory/InventoryUI.cs) | Instance, Inventory, IsOpen, Open, Close, Toggle, SelectSlot, CancelSlotSelection and Refresh manage the two-click move flow. |
| [`Assets/Scripts/Inventory/PlayerInventory.cs`](Assets/Scripts/Inventory/PlayerInventory.cs) | Slots and Changed own item mutations. See Inventory and tools for transfer, exchange and durability contracts. |
| [`Assets/Scripts/Inventory/PlayerMenuLayout.cs`](Assets/Scripts/Inventory/PlayerMenuLayout.cs) | Build constructs fallback UI. CreateTabButton, CreateAnimalList, Panel, Label and Fit share layout operations. |
| [`Assets/Scripts/Inventory/PlayerMenuUI.cs`](Assets/Scripts/Inventory/PlayerMenuUI.cs) | Initialize, Show, Hide and ShowPlayer/ShowCrafting/ShowSettings switch pages. IsOpen and IsPlayerTab expose visibility. |

### Assets/Scripts/Items

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Items/ConstructionItem.cs`](Assets/Scripts/Items/ConstructionItem.cs) | AllowsTerrain, IsDoor, ConnectionFamily and SealsRoom classify placement and joining. |
| [`Assets/Scripts/Items/FoodItem.cs`](Assets/Scripts/Items/FoodItem.cs) | Use feeds a target with Animal data. |
| [`Assets/Scripts/Items/ItemData.cs`](Assets/Scripts/Items/ItemData.cs) | Shared metadata and default Use returning false. |
| [`Assets/Scripts/Items/ToolInstance.cs`](Assets/Scripts/Items/ToolInstance.cs) | Definition, MaximumDurability, CurrentDurability, IsBroken, Unbreakable, CanUse and RecordUse track one tool. |
| [`Assets/Scripts/Items/ToolItem.cs`](Assets/Scripts/Items/ToolItem.cs) | Power, Tier, Unbreakable, MaximumDurability, DurabilityCostPerUse and IsGatheringTool configure Use. |
| [`Assets/Scripts/Items/ToolTier.cs`](Assets/Scripts/Items/ToolTier.cs) | Material enum including titanium entries without matching tools in this catalog. |
| [`Assets/Scripts/Items/ToolType.cs`](Assets/Scripts/Items/ToolType.cs) | Action discriminator for target matching and special handling. |
| [`Assets/Scripts/Items/WorldItemDrop.cs`](Assets/Scripts/Items/WorldItemDrop.cs) | Setup assigns contents and sprite. Burst movement precedes trigger pickup. |

### Assets/Scripts/Player

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Player/CameraFollow.cs`](Assets/Scripts/Player/CameraFollow.cs) | LateUpdate smooths tracking of the assigned target. |
| [`Assets/Scripts/Player/ConstructionPlacement.cs`](Assets/Scripts/Player/ConstructionPlacement.cs) | Bind, HandleConstructionInput, TryPlace and TryDismantle share selection and preview logic. |
| [`Assets/Scripts/Player/PlayerActions.cs`](Assets/Scripts/Player/PlayerActions.cs) | Early Update dispatches gameplay clicks, interaction and menu input. |
| [`Assets/Scripts/Player/PlayerController.cs`](Assets/Scripts/Player/PlayerController.cs) | Instance, ControlsEnabled, SetControlsEnabled and BlockControlsForCurrentFrame gate input. |
| [`Assets/Scripts/Player/PlayerInteraction.cs`](Assets/Scripts/Player/PlayerInteraction.cs) | InteractionDistance, ResolveTarget and TryInteract unify prompts and actions. |
| [`Assets/Scripts/Player/PlayerMovement.cs`](Assets/Scripts/Player/PlayerMovement.cs) | FacingDirection, MovementLocked and SetMovementLocked control Rigidbody2D motion. |

### Assets/Scripts/Resources

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Resources/ResourceClump.cs`](Assets/Scripts/Resources/ResourceClump.cs) | ResourceNode overrides destruction for configurable drops. |
| [`Assets/Scripts/Resources/ResourceDrop.cs`](Assets/Scripts/Resources/ResourceDrop.cs) | Serializable item, minAmount, maxAmount and dropChance. |
| [`Assets/Scripts/Resources/Rock.cs`](Assets/Scripts/Resources/Rock.cs) | Dedicated stone drop implementation. |
| [`Assets/Scripts/Resources/ToolTarget.cs`](Assets/Scripts/Resources/ToolTarget.cs) | RemainingHitPoints, MinimumToolPower, IsUnderpowered and UseTool. Override PlayHitFeedback or OnDestroyed for target behavior. |
| [`Assets/Scripts/Resources/Tree.cs`](Assets/Scripts/Resources/Tree.cs) | Dedicated wood drop implementation. |

### Assets/Scripts/UI

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/UI/WildRootUITheme.cs`](Assets/Scripts/UI/WildRootUITheme.cs) | Shared colors, sprites, CreatePanel, CreateText, CreateButton, CreateHeaderRibbon and durability bar helpers. |

### Assets/Scripts/World

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/World/AnimalPlacementZone.cs`](Assets/Scripts/World/AnimalPlacementZone.cs) | ZoneType marker on a placement collider. |
| [`Assets/Scripts/World/AreaTransition.cs`](Assets/Scripts/World/AreaTransition.cs) | Trigger teleport with a reentry guard. |
| [`Assets/Scripts/World/CaveResourceSpawner.cs`](Assets/Scripts/World/CaveResourceSpawner.cs) | Random node placement with spacing and exclusion tests. DebugRespawnNodes supports refresh. |
| [`Assets/Scripts/World/ConstructionCells.cs`](Assets/Scripts/World/ConstructionCells.cs) | IsOccupied, TryOccupy, Register, Release, Get, Snapshot, ConnectionMask, SetOpen, HasRoof, IsEnclosed, IsProtected and Changed own logical construction state. |
| [`Assets/Scripts/World/ConstructionKind.cs`](Assets/Scripts/World/ConstructionKind.cs) | Identifies the eight supported piece kinds. |
| [`Assets/Scripts/World/ConstructionLayer.cs`](Assets/Scripts/World/ConstructionLayer.cs) | Floor (0), Structure (1), Roof (2). |
| [`Assets/Scripts/World/ConstructionObstruction.cs`](Assets/Scripts/World/ConstructionObstruction.cs) | IsBlocked checks overlap and penetration before closing a doorway. |
| [`Assets/Scripts/World/ConstructionRecord.cs`](Assets/Scripts/World/ConstructionRecord.cs) | Coordinates, layer, item, open and vertical flags. Copy supplies snapshot data. |
| [`Assets/Scripts/World/ConstructionRecovery.cs`](Assets/Scripts/World/ConstructionRecovery.cs) | Item, Claimed and TryRecover guard against duplicate returns. |
| [`Assets/Scripts/World/ConstructionView.cs`](Assets/Scripts/World/ConstructionView.cs) | Bind observes cell changes. IsDoor, InteractionLabel and Interact handle door state. Also updates sprites, collision and roof fade. |
| [`Assets/Scripts/World/GameClock.cs`](Assets/Scripts/World/GameClock.cs) | CurrentTime, Day, Hour and Minute wrap clock state and forward time events. |
| [`Assets/Scripts/World/GameClockState.cs`](Assets/Scripts/World/GameClockState.cs) | Immutable GameTime value and Advance(scaledSeconds) with MinuteChanged, HourChanged and DayChanged. |
| [`Assets/Scripts/World/IInteractable.cs`](Assets/Scripts/World/IInteractable.cs) | Interact contract for facing interaction. |
| [`Assets/Scripts/World/IInteractionPrompt.cs`](Assets/Scripts/World/IInteractionPrompt.cs) | InteractionLabel contract for contextual prompts. |
| [`Assets/Scripts/World/PlacedConstruction.cs`](Assets/Scripts/World/PlacedConstruction.cs) | Initialize, ConfirmPlacement, CanDismantle, TryDismantle and Release tie the live object to Grid, Cell, Layer and Item. |
| [`Assets/Scripts/World/PlacementZoneType.cs`](Assets/Scripts/World/PlacementZoneType.cs) | Invalid, Land, Water and Tank markers. |
| [`Assets/Scripts/World/TerrainManager.cs`](Assets/Scripts/World/TerrainManager.cs) | Instance.GetTerrainType maps tile references to logical terrain. |
| [`Assets/Scripts/World/TerrainToolSystem.cs`](Assets/Scripts/World/TerrainToolSystem.cs) | Instance.UseTool handles shovel fallback and spawns drops. |
| [`Assets/Scripts/World/TerrainType.cs`](Assets/Scripts/World/TerrainType.cs) | Terrain classification including None for missing or unmatched tiles. |
| [`Assets/Scripts/World/WolrdGrid.cs`](Assets/Scripts/World/WolrdGrid.cs) | WorldGrid.Instance owns CellSize, ConstructionCells, coordinate conversion, GetConstruction, RegisterConstruction, UnregisterConstruction, HasRoof, IsProtected and ToggleRoofs. |

### Assets/Scripts/Animals/UI

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/Animals/UI/AnimalHoverTooltip.cs`](Assets/Scripts/Animals/UI/AnimalHoverTooltip.cs) | Bind, pointer enter/exit and Hide manage row details. |
| [`Assets/Scripts/Animals/UI/AnimalInfoUI.cs`](Assets/Scripts/Animals/UI/AnimalInfoUI.cs) | Instance, IsOpen, CurrentAnimal, Open, Close, Refresh, OpenStored and CloseStored support live and stored inspection. |
| [`Assets/Scripts/Animals/UI/AnimalPresentation.cs`](Assets/Scripts/Animals/UI/AnimalPresentation.cs) | Number, Compact and Details format creature records. |
| [`Assets/Scripts/Animals/UI/NetStorageListUI.cs`](Assets/Scripts/Animals/UI/NetStorageListUI.cs) | Configure and Bind populate storage rows for inspection or selection. Observes AnimalInventory.Changed. |
| [`Assets/Scripts/Animals/UI/NetUI.cs`](Assets/Scripts/Animals/UI/NetUI.cs) | Instance, Storage, IsOpen, CanSelectAnimal, HasAnimalSelected, Toggle, Close, CancelPlacement, TrySelectAnimal and TryPlaceSelectedAnimal coordinate release. |

### Assets/Scripts/World/Stations

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/World/Stations/Furnace.cs`](Assets/Scripts/World/Stations/Furnace.cs) | InteractionLabel and Interact select a held-input recipe and request crafting. |

### Assets/Scripts/World/UI

| Source | Responsibility and entry points |
|---|---|
| [`Assets/Scripts/World/UI/GameplayFeedbackUI.cs`](Assets/Scripts/World/UI/GameplayFeedbackUI.cs) | SetInteraction binds the prompt source. Observes Posted and displays messages. |
| [`Assets/Scripts/World/UI/GameplayNotifications.cs`](Assets/Scripts/World/UI/GameplayNotifications.cs) | Static Show publishes Posted(message, repeatKey). |
| [`Assets/Scripts/World/UI/NotificationFeed.cs`](Assets/Scripts/World/UI/NotificationFeed.cs) | Post, GetText and Clear manage bounded expiring messages with repeat keys. |
| [`Assets/Scripts/World/UI/TimeHUD.cs`](Assets/Scripts/World/UI/TimeHUD.cs) | UpdateDisplay and FormatTime render clock changes. |
