# Escape — Sprint 3 Design

This document describes the current implementation, its relationship to the team's sprint responsibilities, and remaining limitations. It does not claim that every planned behavior has been tested.

## Scope and ownership

### Sprint 4 side-view movement

`RoomData.RoomType` is read from JSON and exposed as `Room.IsSideScrolling`
`LevelManager` selects the player's movement mode on every room load and clears
vertical speed before the arrival position is applied
`Player` keeps its existing combat and animation code and delegates side-view
walking, gravity, and grounded jumping to `SideScrollingMovement`
The movement helper works against the same collider interface as normal movement
and uses small time steps so long frames cannot skip platforms
Solid `B` tiles block the player's feet, head, and sides
Side-view rooms leave empty tiles as air instead of generating the usual floor tiles

Room4 connects to Room3 through reciprocal JSON door definitions so the existing
camera transition handles entry and exit without a separate transition path
Pickups share the normal inventory and collected-item persistence
Pause and inventory screens suspend gameplay updates, so falling also pauses
Reset and every room load clear queued movement and vertical speed

| Owner | Responsibility | Main implementation |
| --- | --- | --- |
| Person 1 — Nesrin | Player movement, facing, states, animation, reset | `player/Player.cs` |
| Person 2 — Wyatt | Keyboard commands and player combat/item-use integration | `Inputs/`, player state calls |
| Person 3 — Samiya | Three enemy behaviors, boss, O/P cycling, firing requests | `Enemies/` |
| Person 4 — Rosa | Five pickups, U/I cycling, projectile creation, animation, movement, lifetime, reset | `Items/`, `Projectiles/` |
| Person 5 — Katelynn | Shared sprites/factories, ten blocks, T/Y cycling, reset coordination and integration | `Sprites/`, `Blocks/`, `GameResetCoordinator.cs`, `Game1.cs` |

Subsystem owners implement their own state restoration. Person 5 connects those systems to the shared reset flow. Player item use and boss firing are shared integration points with person 4.

The ownership table records the earlier sprint assignments. Current gameplay includes collision, pickup collection, inventory, and room interactions. `IPlayer` was optional in the ownership plan and is not implemented.

## Overall structure

`Game1` loads shared assets, constructs the player and projectile systems, connects commands/events, and delegates room work to `LevelManager`. The active `Room` owns its blocks, enemies, and items. Update advances behavior and timers; draw displays the resulting state.

```text
KeyboardController -> ICommand -> Player / manager / Game1
Game1 -> Player, LevelManager -> active Room -> blocks, EnemyManager, ItemManager
Game1 -> RoomCombat -> ProjectileManager
Gameplay object -> sprite -> SpriteBatch
R -> ActionCommand -> Game1.Reset -> GameResetCoordinator -> Player, LevelManager, ProjectileManager
```

Room managers update and draw every block, enemy, and item placed in the active room. The projectile manager updates and draws every active shot. Enemies and items continue updating together; there is no selection cycling.

## Shared rendering and assets

`ISprite` provides Position, Update, Draw, and Reset (through `IGameResettable`). Gameplay objects generally contain sprites; not every drawable gameplay object implements `ISprite`. `IBlock` currently extends `ISprite`, while enemies and items use their own interfaces.

`StaticSprite` draws one source rectangle. `AnimatedSprite` advances through rectangles using elapsed time and a frame duration. Its loop catches up when an update spans multiple frames, and frame selection wraps. Both support scaling and sprite effects; the player uses horizontal flipping for left-facing artwork. `PointClamp` keeps pixel art sharp.

`SpriteFactory` creates shared sprites, maps block names to atlas cells, and configures enemy sheets. `ManaSeedSprite` draws synchronized body, outfit, and hair layers for the Forester and chooses standing/walking rows from movement. SpriteFactory.CreatePlayerSprites creates PlayerSprites, which owns the player frame definitions and directional animations.

Register textures in `Content/Content.mgcb`. MonoGame compiles them to XNB assets, loaded with extensionless names:

```csharp
var texture = Content.Load<Texture2D>("Textures/Blocks/PixelPack_Block_Atlas");
```

ContentManager caches and owns these textures. Sprites and projectile factories borrow them rather than disposing them. `Game1` disposes its SpriteBatch on unload. Most artwork is under `Content/Textures`; the item/projectile atlases currently also include `Content/zeldaitems.png`, `Content/zelda.png`, and `Content/boses.png`.

Use explicit source rectangles matching the asset. Frame dimensions need not be identical, but differently sized frames need a consistent visual anchor. Keep premultiplied alpha enabled; the content configuration applies color-key transparency where required. General sprite construction still needs defensive validation of frame arrays and durations.

## Player states and movement

Player stores position, health, and facing direction. PlayerStateMachine tracks Idle, Walking, Attacking, and Damaged, including attack timing and the damage cooldown. PlayerSprites selects and updates the directional sprites. SpriteFactory creates the player sprite set.

- Movement commands supply velocity. Player.Update multiplies it by elapsed time and resolves each axis against solid obstacles.
- Top-down speed is 90 pixels per second. SideScrollingMovement handles horizontal movement, gravity, and grounded jumps in side-view rooms.
- Movement and new sword attacks are blocked while attacking or damaged.
- A sword attack lasts 0.48 seconds. Its damage window runs from 0.12 to 0.36 seconds.
- Damage removes half a heart, shows a 0.72-second reaction, and starts a five-second damage cooldown.
- Reset restores starting health, facing, state, sprites, and timers. LevelManager places Link at the starting room spawn.

Separating state rules and sprites lets animation changes stay separate from movement and health logic. Side-view movement reuses the same player, combat, and inventory.

## Input and commands

GameKeyboardBindings creates the command bindings. KeyboardController runs movement commands while held and other actions once per press. Gameplay commands are blocked during pause, inventory, transitions, and end screens.

The Command pattern keeps keyboard handling separate from player actions. MoveCommand forwards a direction to Player; attack and item commands forward their own actions.

UseEquippedItemCommand uses the selected inventory item. Number keys 1-3 use the same EquippedItemUse rules without changing selection. Bow use requires bow and arrow ownership and one rupee; bombs consume one unit; boomerangs remain owned. Item use checks gameplay state and defeat, but does not block use during a sword attack or damage reaction.

## Blocks

The ten types are grass, dirt, stone, brick, water, wood, sand, ice, metal, and platform. `SpriteFactory.CreateBlockSprite` maps each to a 32x32 atlas region. Game1 displays blocks at scale 2.

`Block` holds type, position, active status, and a sprite. Updating Position also updates the sprite. Blocks have no autonomous movement or collision. `BlockManager` stores all ten, selects one using T/Y, and wraps selection. Reset restores every block and selects the first. This is a demonstration selector, not a complete level map.

## Sprint 3 collision foundation

`ICollidable` exposes world-coordinate `Bounds`, a `Collision` category, and
`IsCollisionEnabled`. Categories identify the role of an object; response handlers
will own damage, pickup collection, and door transitions.

`ISolidCollider` adds `IsSolid` for environmental barriers. `IBlock` extends this
interface. Block bounds follow Position and include the 32x32 tile's rendering
scale. IsCollisionEnabled follows IsActive. Solidity is supplied explicitly through
the Block constructor, independently of the artwork name. The optional parameter
defaults to false for existing demonstration call sites; room loading must supply
the appropriate value for each tile.

Player implements IMoveCollider (which extends ICollidable) with a stable 48x48 body hitbox matching its 16x16
artwork at scale 3. Sword artwork does not enlarge this body hitbox. Player.Position
allows collision responses and room loading to change position while
synchronizing all contained sprites. Existing getPosit() callers remain supported.

Detection requires positive overlap on both axes; touching edges are permitted.
RoomCombat coordinates combat with the active room.
Only active-room enemies are checked;
the overlapping Sprint 2 demonstration blocks are not a room layout.

AABBCollisionDetector.IsColliding checks enabled objects for positive overlap on both axes. Self-collision and non-positive hitbox dimensions return false. Touching edges do not count as overlap. Solidity and collision responses are handled separately. TestCollision.RunAll provides manual checks for detection behavior.

### Environmental movement

`Player.Update` uses `EnvironmentCollisionResolver` to stop at solid tiles. Movement
is split into steps of at most one pixel, with X and Y resolved separately so the
player can slide along walls. `IMoveCollider.Position` keeps the sprites in sync.

LevelManager supplies solid blocks, exterior walls, and blocked doorways from the current room.
The resolver does not handle starting inside a solid tile.

Manual checks passed by Katelynn on October 14, 2026 (working tree based on
`bf0060d`): brick blocks all four sides, sliding works, the player can move away,
and grass is walkable. Multiple-wall corners, obstacle order, large movements,
and starting overlaps still need testing.

## Enemies and boss

All four implement `IEnemy`, including update, draw, position, and reset. They receive `ISprite` instances so movement logic does not need texture coordinates.

| Enemy | Defined behavior |
| --- | --- |
| A — Knight | Random movement in four cardinal directions |
| B — Flying Demon | Eight-direction random movement with varying speed |
| C — Forester | Alternates walking and pausing, with directional layered animation |
| Boss — Sorcerer | Random cardinal movement around the room and a firing request every two seconds while active |

EnemyManager updates, draws, and resets every enemy in the active room. Boss raises FireRequested with a spawn position. RoomCombat subscribes to that event and requests a projectile aimed toward Link. Game1 connects RoomCombat to room changes. Changing rooms clears shots and reconnects boss events; defeated bosses stop firing.

This event-based Observer approach keeps projectile management out of Boss. The boss announces a firing request without storing or drawing the resulting projectile. Reset clears its firing timer; random enemies reset behavior without reseeding their random generators.

## Items

Book, Key, Watch, Heart, and Potion implement `IItem` and each contain a sprite. ItemManager updates and draws every item placed in the active room. All five bob six pixels around their initial position on a two-second cycle using elapsed time. Heart and Potion additionally animate between image frames; the other three use single-frame sprites.

Each item's Reset restores its position, bobbing timer, and sprite animation. ItemManager resets all items in the active room. Items do not yet interact with the player. Their shared movement code is duplicated and could be extracted later without changing this sprint's behavior.

## Projectiles

The responsibilities are split as follows:

| Component | Responsibility |
| --- | --- |
| `ProjectileSprites` | Create the visual sprite for a shot or bomb phase |
| `ProjectileFactory` | Combine independent sprites with projectile behavior |
| `ProjectileManager` | Store, spawn, update, draw, remove, and clear active shots |
| `IProjectile` | Expose Position, IsActive, Update, Draw, and Reset |

Each projectile has its own age, position, and sprite state. Textures may be shared, but sprite instances are not. Directions are validated and normalized so diagonals do not increase speed. Public Position is synchronized to the sprite.

| Type | Current lifecycle |
| --- | --- |
| Arrow | Moves at 100 pixels/second for two seconds; remains visible until three seconds, then expires |
| Bomb | Stationary two-second fuse, one-second explosion display, then finished; each phase uses a static image |
| Boomerang | Moves at 50 pixels/second for three seconds, returns for three seconds, then finishes at its launch point |
| Boss projectile | Moves at 100 pixels/second; expires at six seconds, or is removed after passing the right viewport edge |

Creation and registration are available through:

```csharp
projectileManager.SpawnArrow(position, direction);
projectileManager.SpawnBomb(position);
projectileManager.SpawnBoomerang(position, direction);
projectileManager.SpawnBossProjectile(position, direction);
```

Spawn methods use ProjectileFactory and add the result to the active collection. The Factory pattern centralizes sprite and constructor setup so callers do not repeat it. ProjectileManager manages the active collection, while each projectile class defines its movement and lifetime.

Arrow artwork rotates with travel direction. Boomerang returns to its launch point rather than following Link. Projectile combat checks current-room targets, tracks hits, and checks solid walls. Bomb damage is active only during the explosion, and wall occlusion prevents damage through solid barriers.

Known issue: ProjectileManager currently advances each projectile twice per simulation step. The lifecycle values above are the class settings; observed movement and timers run faster. Explosion sound and bomb-wall notification also use separate transition checks.

## Reset integration

GameResetCoordinator resets the registered wallet, inventory, player, projectiles, and level manager. R reloads Room1, restores starting health and the ten-bomb supply, clears equipment and shots, and resets collected items, explored rooms, unlocked passages, and puzzle progress. The inventory screen and game state also reset.

## Sword combat

SwordHitbox follows Link's facing direction and only deals damage during the active sword window. It records targets hit during the swing so each enemy takes damage at most once per swing. A new attack clears that record.

CombatCollisionHandler checks player contact and sword hits against damageable enemies. EnemyCombatState shares enemy health, damage feedback, defeat, and reset behavior. RoomCombat connects these checks to the active room and delegates projectile damage to ProjectileManager.

## Verification checklist

The latest build check completed with zero errors and nine warnings. The following are manual acceptance checks to perform and record, not claims of completed tests. For each, record date, tester, commit, observed result, and any issue number. No gameplay passes are recorded here.

| Check | Expected result / known issue to observe | Status |
| --- | --- | --- |
| Fresh release ZIP | Extract separately, restore tools, build and run with all textures present | Pending |
| Startup | Player and selected block/enemy/item visible; no automatic projectiles | Pending |
| Player movement | WASD/arrows work; release returns to idle; facing changes | Pending |
| Combined keys | W+Up must not double speed; perpendicular keys must follow the agreed cardinal rule | Known code issue; retest after fix |
| Attack | Z/N starts and completes a directional attack; repeat and interrupt to check frame restart | Pending; restart limitation known |
| Damage | E shows feedback and normally returns to idle after 0.96 seconds; test Z/N and item use during damage | Pending; interruption limitation known |
| Blocks | Cycle all ten, wrap both directions, hold T/Y without repeated cycling; no movement | Pending |
| Enemies | Confirm all placed enemies move and animate together, and combat affects each damageable enemy | Pending |
| Boss | While selected, fires every two seconds; independent shots expire; reset clears timer/shots | Pending |
| Items | Confirm all placed pickups appear and update together; reset restores their positions and animations | Pending |
| Player shots | After waiting ten seconds, press 1–3 in each facing direction; each starts a fresh lifecycle | Pending; arrow orientation limitation known |
| Multiple shots | Shots have independent positions and timers, and expire without affecting each other | Pending |
| Bomb/boomerang | Fuse/explosion timing works; boomerang returns to launch point | Pending |
| Full reset | Test during attack, damage, explosion, and return; clear shots and restore all selections | Pending |
| Quit | Q exits the game | Pending |

## Team workflow and submission

Use feature branches, small PRs, and review before merging into main. Build and exercise affected controls after integration. Subsystem tests and documented manual checks remain each owner's responsibility.

One teammate creates the final GitHub release from main/master, verifies its source ZIP, and uploads it to the sprint assignment on Carmen. Every teammate submits the separate peer review including themselves. Coordinate the grader meeting or permitted task-board evidence. Repository documentation does not establish that these external submissions are complete. Any approved extension should be documented accurately in the release without assuming it changes other deadlines.

## Sprint 3 - Combat (Samiya)

CombatCollisionHandler uses the shared AABBCollisionDetector and IDamageable for all enemy types. EnemyCombatState shares health, flashing, defeat, and reset behavior. SwordHitbox follows Link's facing and tracks one hit per target per swing. Player manages health and its damage cooldown.

ICombatProjectile exposes bounds, target faction, and hit registration. ProjectileHitTracker prevents repeat hits; arrows and boss shots disappear on contact, bombs enable damage only during explosions, and boomerangs retain their return behavior. ProjectileManager resolves damage against current-room enemies or Link. Room changes clear shots and reconnect boss firing events; defeated bosses stop firing. Room JSON places Enemy C and the boss. EnemyMovement uses the shared EnvironmentCollisionResolver and reverses blocked direction components. Room supplies obstacles, with enemy-only door barriers to keep enemies inside while leaving player doors unchanged. ProjectileManager checks solid tiles in short movement steps to avoid tunneling. Arrows and boss shots are consumed at walls; boomerangs return early and disappear if blocked on return. Explosion damage uses a wall-occlusion check. Non-solid tiles remain passable.
Player manages health and a damage cooldown. EnemyA manages health, flashing, and defeat. Reset restores health and combat state; changing rooms cancels active sword attacks.

## Level Handling and Loading

### Overview

The level-loading system is responsible for loading room layouts from JSON files. It constructs the objects within each room, and handles transitions between rooms. This separates level data from the code that creates and manages the game world, making it easier to add or modify rooms without changing the room-construction logic.

### Room Data and Parsing

`RoomParser` reads room definitions from JSON files and converts them into `RoomData` objects. `RoomData` stores information such as the room name, initial player spawn position, tile map, and door definitions. Each `DoorData` entry identifies the door's direction, destination room, destination door, and spawn coordinates.

Keeping room layouts in external files allows the team to modify room arrangements and connections independently of the C# implementation. It also allows for scalability as more rooms can be added easily

### Room Construction

The `escape.Levels.Room` class constructs the game objects for a room. It creates the floor, blocks, enemies, items, exterior walls, and runtime door collision objects using the parsed room data. 

Each json file requires a tilemap of 12x7. Each room has a default set of walls and floor, but this tile map allows level designers to easily place obstacles, enemies and items without knowing code.

The room provides update, draw, and reset operations for the objects within it. It also uses door-direction information to determine where exterior walls should have openings.

### Level Management and Transitions

`LevelManager` is responsible for loading rooms and maintaining the currently active room through its `CurrentRoom` property. When a room is loaded, the manager constructs the room, initializes the player's spawn position, updates the player's collision obstacles, and connects boss projectile events to the projectile manager.

When the player touches a door, the manager uses the door's destination room and destination-door information to locate the corresponding spawn position. It then loads the destination room and creates the player at that spawn. This keeps room transitions centralized rather than having the main game class directly construct or manage rooms.

### Door States

DoorStateMachine is the source of truth for a door's state. The supported states are:
- Open: the passage can be traversed.
- Locked: traversal requires a key; a successful unlock consumes one key.
- Bombable: the passage is blocked until a bomb opens it.
- PuzzleLocked: the passage remains blocked until its associated block puzzle is solved.
- Bombed: the bombable passage has been opened.
The state machine owns the rules for traversal, unlocking, and bombing. Door exposes the relevant state checks and delegates state changes to the state machine. LevelManager records passage changes so that opened passages remain open when rooms are revisited.

### Design Decisions and Component Interaction

The design separates room parsing, room construction, and room management into distinct responsibilities. `RoomParser` handles reading external data, `RoomData` represents the parsed configuration, `Room` constructs the game-world objects, and `LevelManager` controls which room is active.

The system reuses the existing `Door` collision representation to connect door collisions with room transitions. `Game1` invokes the level manager's transition check during the game update loop, while the level manager handles the actual room change.

This design makes it possible to add rooms by creating new JSON files and defining their tile maps, spawn positions, and door connections, without requiring a separate room-management implementation for every room.


### JSON Room File Design

Each room is defined in an external JSON file stored in the `Content/Levels` directory. The JSON format separates room layout data from the code responsible for constructing and managing rooms.

Each file contains the room's name, default player spawn coordinates, tile map, and door connections.

- **Name:** Identifies the room.
- **SpawnX and SpawnY:** Define the player's default spawn position when the room is loaded normally.
- **TileMap:** Represents the room's layout as rows of tile symbols. The room constructor uses these symbols to create blocks, enemies, and items.
- **Doors:** Defines the room's doorways and their connections to other rooms. Each door specifies its direction, destination room, destination door direction, and spawn coordinates.

The `RoomParser` reads the JSON file and converts its contents into a `RoomData` object. The `Room` class then uses this data to construct the room's objects, while `LevelManager` uses the room and door information to manage loading and transitions.

Door connections use room identifiers and door directions rather than direct references to other room objects. When a transition occurs, the level manager loads the destination room and finds the corresponding doorway's spawn coordinates. This allows rooms to define their connections through data instead of requiring hard-coded transitions.

# JSON File Example

```json
{
  "Name": "Room1",
  "SpawnX": 250,
  "SpawnY": 250,
  "TileMap": [
    "(0)(0)(0)(0)(0)(0)(0)(0)(0)(0)(0)(0)",
    "(0)(0)(0)(0)(0)(0)(0)(0)(K)(0)(0)(0)",
    "(0)(0)(B)(0)(0)(0)(0)(0)(0)(B)(0)(0)",
    "(0)(0)(0)(0)(0)(E)(0)(0)(0)(0)(0)(0)",
    "(0)(0)(B)(0)(0)(0)(0)(0)(0)(B)(0)(0)",
    "(0)(0)(0)(0)(0)(0)(0)(0)(0)(0)(0)(0)",
    "(0)(0)(0)(0)(0)(0)(0)(0)(0)(0)(0)(0)"
  ],
  "Doors": [
    {
      "Direction": "Right",
      "DestinationRoom": "Room3",
      "DestinationDoor": "Left",
      "SpawnX": 100,
      "SpawnY": 200
    }
  ]
}
```

## Sprint 4 - Game States (Samiya)

GameStateManager centralizes gameplay, pause, inventory, transition, game-over, and victory states. Game1 gates updates/collisions; KeyboardController gates gameplay commands. IInventoryScreen and IGameTransition separate state ownership from inventory rendering and camera animation. Restart resets inventory/player and reloads Room 1. See [integration contracts](docs/game-states.md).

EquippedItemUse connects the shared IInventory selection to player/projectile actions and checks gameplay state before using or consuming an item. BasicInventoryScreen highlights current equipment when reopened; the IInventoryScreen replacement point remains available for the final inventory UI.

ScreenTransition implements IGameTransition using Camera interpolation. Game1 slides outgoing/incoming render targets, keeping the HUD stationary during room transitions. LevelManager derives slide direction from room map coordinates. Audio loads the supplied music/effect assets; M changes only MediaPlayer mute state.


## HUD, Inventory, and Dungeon Map

### Overview

The HUD, inventory, and dungeon map systems are responsible for displaying the player's current resources and equipment, and providing maps of the dungeon's explored and unexplored areas. These components separate inventory data from its visual representation so that the HUD and inventory screen can display the same information without maintaining separate item states.

### Inventory Management

The `Inventory` class manages the player's collected items and equipment. It stores item quantities using a dictionary keyed by `ItemType`, allowing the game to check whether an item is owned and retrieve its current quantity.

The inventory provides methods for adding and removing items, checking ownership, retrieving quantities, and equipping items. Equipment selection is maintained by the inventory rather than by the HUD or inventory screen. This allows both interfaces to display the currently equipped item consistently.

The inventory also exposes events such as `ItemAdded`, `ItemRemoved`, and `ItemEquipped` so other components can respond to inventory changes without directly managing the inventory's internal data.

### HUD Design

The `HUD` class is responsible for displaying the player's health, rupees, keys, bombs, sword, and currently equipped item. It receives the player and inventory references along with the textures and font needed for rendering.

The HUD reads information directly from the player and inventory rather than storing duplicate values. This ensures that displayed health, quantities, and equipment reflect the current game state.

The HUD also contains the dungeon minimap. Its room layout is displayed only when the player has collected the Map item. The player's position marker remains visible even without the Map, and collecting the Compass reveals a blinking marker indicating the Triforce's location. This allows players to navigate toward the objective before obtaining the full map.

### Inventory Screen Design

`BasicInventoryScreen` handles the visual representation of the player's inventory. It displays the inventory background, item slots, selection indicator, equipment, and dungeon map.

The screen uses the shared inventory data to determine which items are owned and which item is equipped. Keyboard navigation allows the player to move between inventory slots and select equipment. Empty slots remain selectable but cannot equip an item.

The Map and Compass icons are displayed in their designated inventory map area when the corresponding items have been collected. The inventory map also displays explored rooms, allowing the player to track dungeon progress.

The inventory screen is responsible for presentation and selection input, while the `Inventory` class remains responsible for the actual item ownership and equipment state.

### Dungeon Map and Exploration Tracking

The `DungeonMap` class generates the dungeon map from the existing room JSON files rather than relying on manually entered room positions. It reads each room through `RoomParser` and stores its map coordinates, room connections, and tile information.

Room connections are derived from the room door definitions. This allows the map to reflect the same room relationships used by the level-loading system.

Exploration is tracked using a collection of explored room identifiers. When the player enters a room, that room is marked as explored. The inventory map uses this information to display only rooms the player has discovered.

`MinimapLayout` converts the dungeon room coordinates into screen positions for rendering the HUD minimap. This keeps map positioning separate from the inventory and HUD drawing code.

The dungeon map also identifies the room containing the Triforce by checking the room tile data. When the player owns the Compass, the HUD and inventory map can display a blinking waypoint at that room's position.

### Component Interaction

The systems interact as follows:

- `Inventory` stores item ownership, quantities, and equipment selection.
- `HUD` reads player and inventory information to display the player's current status and minimap.
- `BasicInventoryScreen` reads the same inventory data to display items, equipment, and explored rooms.
- `DungeonMap` reads room JSON data and maintains room positions, connections, and exploration state.
- `MinimapLayout` converts dungeon coordinates into positions used by the HUD.
- `Game1` connects the active level's dungeon map and current room to the HUD and updates the dungeon map during gameplay.

This design separates game data, dungeon exploration, and visual presentation. It also allows the HUD and inventory screen to share the same inventory and dungeon information without duplicating their underlying logic.

### Economy

RupeeWallet owns the player's rupee balance independently of the inventory and HUD. It exposes the current Balance, an Add operation for collecting rupees, and TrySpend for spending them. TrySpend returns whether the requested amount could be paid and only deducts the balance when sufficient rupees are available.

Game1 creates the wallet and registers it with the reset system. The same wallet instance is passed to the HUD, LevelManager, and rooms.
- Room adds rupees to the wallet when a rupee pickup is collected.
- Item-use logic receives the wallet's spending operation.
- HUD reads Balance directly when drawing the rupee counter.
- A game reset clears the wallet.