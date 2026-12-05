# Procedural Dungeon Crawler MVP

A top-down roguelike twin-stick shooter inspired by *The Binding of Isaac*, built in **C# (.NET)** using **Raylib-cs** and rendered with built-in 2D geometric shapes. Players traverse procedurally generated dungeon floors modeled as an **undirected cyclic graph**, collect stackable upgrades, absorb enemy stat orbs, and fight scaling bosses across infinite floors.

---

## Features

- **Undirected Cyclic Graph Dungeon:** Each floor generates 8–10 connected rooms on a 2D virtual grid with 2–3 extra loop edges so the stage forms true cycles rather than a tree.
- **BFS Connectivity & Special Room Placement:** Breadth-First Search validates that every room is reachable from the Start room and places the Boss room at the furthest shortest-path distance.
- **Stackable Item System ($O(1)$ Lookup):** Treasure rooms grant passive and active items stored in a Hash Map (`Dictionary<string, AcquiredItem>`) that scale in effectiveness when multiple copies are collected across floors.
- **Enemy Stat Orb Drops:** Defeated enemies have a Luck-based chance to drop stackable stat orbs (`Move Speed`, `Fire Rate`, `Max Health`, `Luck`, and `Projectile Speed`).
- **Infinite Floor Scaling:** Clearing the Boss room opens a portal to the next floor, scaling enemy health, damage, enemy count, and multi-boss encounters.
- **Start Screen & Local Top-10 Leaderboard:** Supports custom player name entry and persists the top 10 runs (ranked by floor reached, kills, and clear time) to `leaderboard.txt`.
- **Live Graph Minimap:** Displays discovered rooms, neighboring rooms, room types, and interconnecting doorway edges in the top-right HUD.

---

## Controls

| Key(s) | Action |
| :--- | :--- |
| **`W` `A` `S` `D`** | Move player |
| **`Up` `Down` `Left` `Right`** | Fire projectiles in cardinal directions |
| **`Spacebar`** | Activate **Yoshi** ability (eats nearby non-boss enemies when charged) |
| **`Enter`** | Start run from the Start Screen |
| **`R`** | Restart run immediately from the Game Over screen |
| **`M`** | Return to the Start Screen & Leaderboard from Game Over |
| **`ESC`** | Quit the game |

---

## Project Structure

```text
DungeonCrawlerMVP/
├── Makefile                    # Build, run, and clean automation targets
├── DungeonCrawlerMVP.csproj    # .NET project file referencing Raylib-cs
├── Program.cs                  # Main 60 FPS Raylib loop, UI states, combat, & rendering
├── leaderboard.txt             # Auto-generated local storage for top 10 runs
├── Graph/
│   ├── RoomType.cs             # Enum: Start, Normal, Treasure, Boss
│   ├── Room.cs                 # Graph vertex storing coordinates, type, & entity lists
│   └── DungeonGraph.cs         # Adjacency list graph, cycle metrics, & BFS traversal
├── Generation/
│   └── FloorGenerator.cs       # Procedural floor carver, loop generator, & enemy scaler
├── Entities/
│   ├── Player.cs               # Player movement, combat stats, & O(1) item HashMap
│   ├── Enemy.cs                # Enemy/Boss AI state, firing timers, & summon cooldowns
│   ├── Projectile.cs           # Player and enemy projectile physics & damage
│   └── StatOrb.cs              # Enemy-dropped stat pickups and HUD labels
├── Items/
│   └── ItemModifier.cs         # Item definitions and stack-based effectiveness scaling
└── UI/
    ├── GameState.cs            # Enum: StartScreen, Playing, GameOver
    ├── LeaderboardEntry.cs     # Serializable run record (Name, Floor, Kills, Time)
    └── LeaderboardManager.cs   # File-backed top-10 sorting and persistence
```

---

## Data Structures & Algorithms

### 1. Undirected Cyclic Graph (`Graph/DungeonGraph.cs`, `Graph/Room.cs`)
- **Representation:** Stored as an adjacency list (`Dictionary<Room, List<Room>>`), where each `Room` vertex holds its virtual grid coordinates `(GridX, GridY)`, `RoomType`, clear status, and active entity lists. Doorways between adjacent rooms are stored as bidirectional edges.
- **Cycle Guarantee:** After carving a spanning tree of $V \in [8, 10]$ rooms, the generator scans for orthogonally adjacent grid rooms that are not yet connected and adds $2$ to $3$ extra edges. By Euler's formula for connected planar graphs, adding $k$ edges to a spanning tree creates $C = E - V + 1 = k$ independent cycles, giving the player alternate routes and flanking loops.
- **Complexity:** Neighbor lookups via `GetNeighbors(room)` run in $O(1)$ average time; adding vertices and undirected edges runs in $O(1)$ amortized time.

### 2. Breadth-First Search (`DungeonGraph.GetShortestDistancesBfs`)
- **Purpose:** Performs a level-order traversal using a `Queue<Room>` starting from `StartRoom` (`(0, 0)`).
- **Usage:**
    1. Verifies graph connectivity (`distances.Count == graph.RoomCount`).
    2. Computes the exact shortest-path step distance from `StartRoom` to every room on the floor.
    3. Places the `Boss` room at the vertex with the **maximum shortest-path distance** and selects a `Treasure` room at distance $\ge 2$.
- **Complexity:** $O(V + E)$ time and $O(V)$ auxiliary space.

### 3. Hash Map (`Dictionary<string, AcquiredItem>` in `Entities/Player.cs`)
- **Purpose:** Maps unique item keys (`"multishot"`, `"swift_boots"`, `"heavy_tears"`, `"yoshi"`) to `AcquiredItem` records containing the item definition and current stack count.
- **Complexity:** Collecting an item (`CollectItem`), checking ownership (`HasItem`), and querying stack counts (`GetItemStacks`) execute in $O(1)$ average time.

### 4. Dynamic Arrays (`List<T>`)
- **Per-Room Entity Management:** Each `Room` maintains `List<Enemy> Enemies`, `List<Projectile> Projectiles`, and `List<StatOrb> Orbs`. Storing these lists on the `Room` vertex preserves uncollected orbs and room state if the player backtracks through a cycle.
- **Leaderboard Management:** `LeaderboardManager` maintains a dynamic `List<LeaderboardEntry>` sorted in descending order by floor reached and enemies killed, trimmed to the top 10 records on disk.

---

## Gameplay Mechanics & Infinite Scaling

### Treasure Room Items (Stackable)
| Item | Type | Stack 1 Effect | Additional Stack Scaling |
| :--- | :--- | :--- | :--- |
| **Multishot** | Passive | Fires a 3-projectile spread | $+2$ projectiles per extra stack (`3 -> 5 -> 7...`) |
| **Swift Boots** | Passive | $+30\%$ movement speed | $+30\%$ movement speed per stack (`1.3x -> 1.6x...`) |
| **Heavy Tears** | Passive | $2.0\times$ damage, $1.45\times$ tear radius | $+100\%$ damage and $+45\%$ radius per stack |
| **Yoshi** | Active | Eats nearest non-boss enemy (`Spacebar`); 4-kill recharge | Stacks 1–4 reduce cooldown (`4 -> 3 -> 2 -> 1` kill); Stacks 5+ eat $+1$ extra enemy per use |

### Enemy Stat Orbs
Defeated enemies roll against the player's **Luck** stat (starts at **5%**, $+10\%$ per Luck orb, capped at **90%**) to drop one of five stackable orbs:
- **Move Speed (Sky Blue):** $+25$ movement speed
- **Fire Rate (Orange):** $+15\%$ fire rate multiplier
- **Health (Green):** $+20$ Max HP and heals $20$ HP
- **Luck (Magenta):** $+10\%$ orb drop chance
- **Projectile Speed (Gold):** $+65$ projectile travel speed

### Floor Difficulty Progression
For floor number $F \ge 1$ (with depth $d = F - 1$):
- **Normal Enemies:** Spawn $2 + \lfloor d / 2 \rfloor$ to $4 + \lfloor d / 2 \rfloor$ per combat room with $30 + 12d$ HP and $16 + 4d$ contact damage (single aimed shots deal $0.8\times$ contact damage).
- **Boss Encounters:** Bosses have $350 + 110d$ HP, $36 + 10d$ contact damage, fire 3-projectile spreads ($0.75\times$ contact damage), and summon **3 normal enemies every 3 seconds**.
- **Boss Count Formula:** $\lfloor 1.0 + 0.1 \times (F - 1) \rfloor$ — **1 boss** on Floors 1–10, **2 bosses** on Floors 11–20, **3 bosses** on Floors 21–30, and so on.

---

## Step-by-Step Walkthrough of a Generated Floor

Below is a trace of `FloorGenerator.GenerateFloor(floorNumber: 1)` producing a 9-room stage ($V = 9$):

### Step 1: Virtual Grid Expansion (8–10 Rooms)
Starting from `Room(0, 0)` (`Start`), the generator randomly picks an existing room and carves into an unoccupied cardinal neighbor (`N`, `S`, `E`, `W`) until $V = 9$ rooms exist:

```text
          (0,-2) --- (1,-2)
            |          |
(-1,-1) -- (0,-1) -- (1,-1)
            |
(-1, 0) -- (0, 0)[S]
            |
           (0, 1) -- (1, 1)
```

### Step 2: Cycle Creation (Adding Loop Edges)
At the end of tree expansion, the graph has $V = 9$ vertices and $E = 8$ edges. The generator scans for adjacent grid pairs lacking an edge:
- Candidates found: `[(0,-1), (1,-1)]`, `[(1,-2), (1,-1)]`, and `[(-1,-1), (-1,0)]`.
- It randomly selects **2 loop edges** (`[(0,-1), (1,-1)]` and `[(-1,-1), (-1,0)]`) and adds them via `AddUndirectedEdge`.
- **Graph Verification:** $V = 9$, $E = 10 \implies C = E - V + 1 = 10 - 9 + 1 = 2$ independent cycles (`(0,0)-(0,-1)-(-1,-1)-(-1,0)` and `(0,-1)-(1,-1)-(1,-2)-(0,-2)`).

### Step 3: Adjacency List Representation
```text
Room( 0,  0) [Start]    -> [ Room(0,-1), Room(-1,0), Room(0,1) ]
Room( 0, -1) [Normal]   -> [ Room(0,0), Room(0,-2), Room(-1,-1), Room(1,-1) ]
Room(-1,  0) [Normal]   -> [ Room(0,0), Room(-1,-1) ]
Room( 0,  1) [Normal]   -> [ Room(0,0), Room(1,1) ]
Room(-1, -1) [Normal]   -> [ Room(0,-1), Room(-1,0) ]
Room( 0, -2) [Normal]   -> [ Room(0,-1), Room(1,-2) ]
Room( 1, -1) [Normal]   -> [ Room(0,-1) ]
Room( 1,  1) [Normal]   -> [ Room(0,1) ]
Room( 1, -2) [Normal]   -> [ Room(0,-2) ]
```

### Step 4: BFS Shortest-Path Distances & Special Room Assignment
`GetShortestDistancesBfs(Room(0, 0))` traverses the graph level by level:
- **Distance 0:** `Room(0, 0)` *(Start)*
- **Distance 1:** `Room(0, -1)`, `Room(-1, 0)`, `Room(0, 1)`
- **Distance 2:** `Room(0, -2)`, `Room(-1, -1)`, `Room(1, -1)`, `Room(1, 1)`
- **Distance 3:** `Room(1, -2)`

Results:
1. **Connectivity Check:** `distances.Count == 9 == graph.RoomCount` (valid connected graph).
2. **Boss Room Assignment:** `Room(1, -2)` has the highest shortest-path distance (`3`) and is assigned `RoomType.Boss` with 1 Floor-1 Boss (`350 HP`, `36 DMG`).
3. **Treasure Room Assignment:** Among rooms at distance $\ge 2$, `Room(1, 1)` is selected as `RoomType.Treasure` and assigned a pedestal containing **Multishot**.

### Step 5: Gameplay Execution
1. The player spawns in `Room(0, 0)` with unlocked green doors leading North, West, and South.
2. Entering `Room(0, 1)` locks all doors (`Color.Maroon`) until its 3 enemies are defeated, dropping a **Fire Rate** orb.
3. Moving East into `Room(1, 1)` unlocks the **Multishot** pedestal (`AcquiredItems["multishot"] = { Stacks: 1 }`), immediately upgrading the player's attacks to a 3-projectile spread.
4. Navigating North through the cyclic upper loop reaches `Room(1, -2)` (`Boss`, purple door). Defeating the Boss and its summoned minions spawns the magenta exit portal to **Floor 2**.

---

## Build & Run Instructions

### Prerequisites
- [.NET SDK](https://dotnet.microsoft.com/download) (`.NET 8.0` or `.NET 10.0`)
- `make` (GNU Make / MinGW / WSL / macOS / Linux)

### Using the `Makefile`
```bash
# Restore NuGet packages (Raylib-cs) and compile the project
make build

# Build and launch the game window
make run

# Remove build artifacts
make clean
```

### Running Directly with .NET CLI
```bash
dotnet restore
dotnet run
```