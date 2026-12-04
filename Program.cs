using System.Numerics;
using DungeonCrawlerMVP.Entities;
using DungeonCrawlerMVP.Generation;
using DungeonCrawlerMVP.Graph;
using Raylib_cs;

const int screenWidth = 960;
const int screenHeight = 640;
const int wallMargin = 40;

Raylib.InitWindow(screenWidth, screenHeight, "Procedural Dungeon Crawler MVP");
Raylib.SetTargetFPS(60);

var generator = new FloorGenerator();
var rng = new Random();
OrbType[] allOrbTypes = Enum.GetValues<OrbType>();

int currentFloor = 1;
DungeonGraph dungeon = generator.GenerateFloor(currentFloor);
Room currentRoom = dungeon.StartRoom!;
HashSet<Room> visitedRooms = new() { currentRoom };
var player = new Player(new Vector2(screenWidth / 2f, screenHeight / 2f));

float fireCooldown = 0f;
float invulnTimer = 0f;
float tongueTimer = 0f;
List<Vector2> tongueTargets = new();

string pickupToast = "";
float pickupToastTimer = 0f;
bool isGameOver = false;

void ResetRun()
{
    currentFloor = 1;
    dungeon = generator.GenerateFloor(currentFloor);
    currentRoom = dungeon.StartRoom!;
    visitedRooms = new HashSet<Room> { currentRoom };
    player = new Player(new Vector2(screenWidth / 2f, screenHeight / 2f));
    fireCooldown = 0f;
    invulnTimer = 0f;
    tongueTimer = 0f;
    tongueTargets.Clear();
    pickupToast = "";
    pickupToastTimer = 0f;
    isGameOver = false;
}

Rectangle GetDoorRect(int dx, int dy)
{
    float cx = screenWidth / 2f;
    float cy = screenHeight / 2f;
    const float doorSpan = 74f;
    const float doorDepth = 16f;

    return (dx, dy) switch
    {
        (0, -1) => new Rectangle(cx - doorSpan / 2f, wallMargin - doorDepth / 2f, doorSpan, doorDepth), // North
        (0, 1)  => new Rectangle(cx - doorSpan / 2f, screenHeight - wallMargin - doorDepth / 2f, doorSpan, doorDepth), // South
        (-1, 0) => new Rectangle(wallMargin - doorDepth / 2f, cy - doorSpan / 2f, doorDepth, doorSpan), // West
        (1, 0)  => new Rectangle(screenWidth - wallMargin - doorDepth / 2f, cy - doorSpan / 2f, doorDepth, doorSpan), // East
        _ => new Rectangle()
    };
}

while (!Raylib.WindowShouldClose())
{
    float dt = Raylib.GetFrameTime();

    if (isGameOver)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.R))
            ResetRun();

        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);
        Raylib.DrawText("YOU DIED", screenWidth / 2 - 110, screenHeight / 2 - 60, 44, Color.Red);
        Raylib.DrawText($"Reached Floor {currentFloor}", screenWidth / 2 - 95, screenHeight / 2, 24, Color.RayWhite);
        Raylib.DrawText("Press [R] to Restart", screenWidth / 2 - 115, screenHeight / 2 + 45, 22, Color.LightGray);
        Raylib.EndDrawing();
        continue;
    }

    fireCooldown = Math.Max(0f, fireCooldown - dt);
    invulnTimer = Math.Max(0f, invulnTimer - dt);
    tongueTimer = Math.Max(0f, tongueTimer - dt);
    pickupToastTimer = Math.Max(0f, pickupToastTimer - dt);

    // 1. WASD Movement
    Vector2 moveDir = Vector2.Zero;
    if (Raylib.IsKeyDown(KeyboardKey.W)) moveDir.Y -= 1;
    if (Raylib.IsKeyDown(KeyboardKey.S)) moveDir.Y += 1;
    if (Raylib.IsKeyDown(KeyboardKey.A)) moveDir.X -= 1;
    if (Raylib.IsKeyDown(KeyboardKey.D)) moveDir.X += 1;

    if (moveDir != Vector2.Zero)
    {
        Vector2 nextPos = player.Position + Vector2.Normalize(moveDir) * player.GetMoveSpeed() * dt;
        player.Position = new Vector2(
            Math.Clamp(nextPos.X, wallMargin + player.Radius, screenWidth - wallMargin - player.Radius),
            Math.Clamp(nextPos.Y, wallMargin + player.Radius, screenHeight - wallMargin - player.Radius)
        );
    }

    // 2. Yoshi Active Ability (Spacebar)
    if (Raylib.IsKeyPressed(KeyboardKey.Space) && player.TryEatEnemies(currentRoom.Enemies, out var eatenPositions))
    {
        tongueTargets = eatenPositions;
        tongueTimer = 0.15f;
    }

    // 3. Arrow Key Shooting
    Vector2 shootDir = Vector2.Zero;
    if (Raylib.IsKeyDown(KeyboardKey.Up)) shootDir.Y -= 1;
    if (Raylib.IsKeyDown(KeyboardKey.Down)) shootDir.Y += 1;
    if (Raylib.IsKeyDown(KeyboardKey.Left)) shootDir.X -= 1;
    if (Raylib.IsKeyDown(KeyboardKey.Right)) shootDir.X += 1;

    if (shootDir != Vector2.Zero && fireCooldown <= 0f)
    {
        Vector2 baseDir = Vector2.Normalize(shootDir);
        int count = player.GetProjectileCount();
        float spreadStep = 0.18f;

        for (int i = 0; i < count; i++)
        {
            float angleOffset = (i - (count - 1) / 2f) * spreadStep;
            float cos = MathF.Cos(angleOffset);
            float sin = MathF.Sin(angleOffset);
            Vector2 dir = new(baseDir.X * cos - baseDir.Y * sin, baseDir.X * sin + baseDir.Y * cos);

            currentRoom.Projectiles.Add(new Projectile(
                player.Position,
                dir * player.GetProjectileSpeed(),
                player.GetProjectileRadius(),
                player.GetProjectileDamage()
            ));
        }

        fireCooldown = player.GetFireCooldown();
    }

    // 4. Update Projectiles & Enemy Hit Detection
    for (int i = currentRoom.Projectiles.Count - 1; i >= 0; i--)
    {
        var proj = currentRoom.Projectiles[i];
        proj.Position += proj.Velocity * dt;

        bool hitWall = proj.Position.X < wallMargin || proj.Position.X > screenWidth - wallMargin ||
                       proj.Position.Y < wallMargin || proj.Position.Y > screenHeight - wallMargin;
        if (hitWall)
        {
            currentRoom.Projectiles.RemoveAt(i);
            continue;
        }

        for (int e = currentRoom.Enemies.Count - 1; e >= 0; e--)
        {
            var enemy = currentRoom.Enemies[e];
            if (Vector2.Distance(proj.Position, enemy.Position) <= proj.Radius + enemy.Radius)
            {
                enemy.Health -= proj.Damage;
                currentRoom.Projectiles.RemoveAt(i);

                if (enemy.Health <= 0)
                {
                    Vector2 dropPos = enemy.Position;
                    currentRoom.Enemies.RemoveAt(e);
                    player.OnEnemyKilled();

                    if (rng.NextDouble() < player.GetDropChance())
                    {
                        OrbType chosenType = allOrbTypes[rng.Next(allOrbTypes.Length)];
                        currentRoom.Orbs.Add(new StatOrb(dropPos, chosenType));
                    }
                }
                break;
            }
        }
    }

    // 5. Update Enemy AI Movement & Contact Damage
    for (int i = 0; i < currentRoom.Enemies.Count; i++)
    {
        var enemy = currentRoom.Enemies[i];
        Vector2 toPlayer = player.Position - enemy.Position;
        if (toPlayer != Vector2.Zero)
            enemy.Position += Vector2.Normalize(toPlayer) * enemy.Speed * dt;

        // Soft separation so enemies/bosses don't completely overlap
        for (int j = i + 1; j < currentRoom.Enemies.Count; j++)
        {
            var other = currentRoom.Enemies[j];
            Vector2 diff = enemy.Position - other.Position;
            float dist = diff.Length();
            float minDist = enemy.Radius + other.Radius;
            if (dist > 0.01f && dist < minDist)
            {
                Vector2 push = Vector2.Normalize(diff) * (minDist - dist) * 0.5f;
                enemy.Position += push;
                other.Position -= push;
            }
        }

        if (invulnTimer <= 0f && Vector2.Distance(player.Position, enemy.Position) <= player.Radius + enemy.Radius)
        {
            player.Health = Math.Max(0, player.Health - (int)MathF.Round(enemy.Damage));
            invulnTimer = 0.75f;
            if (player.Health <= 0)
                isGameOver = true;
        }
    }

    if (currentRoom.Enemies.Count == 0)
        currentRoom.IsCleared = true;

    // 6. Collect Dropped Stat Orbs
    for (int i = currentRoom.Orbs.Count - 1; i >= 0; i--)
    {
        var orb = currentRoom.Orbs[i];
        if (Vector2.Distance(player.Position, orb.Position) <= player.Radius + orb.Radius)
        {
            player.ApplyOrb(orb.Type);
            pickupToast = orb.GetPickupLabel();
            pickupToastTimer = 1.4f;
            currentRoom.Orbs.RemoveAt(i);
        }
    }

    // 7. Treasure Room Item Pedestal Pickup
    Vector2 roomCenter = new(screenWidth / 2f, screenHeight / 2f);
    if (currentRoom.Type == RoomType.Treasure && currentRoom.TreasureItem is not null)
    {
        if (Vector2.Distance(player.Position, roomCenter) <= player.Radius + 20f)
        {
            var item = currentRoom.TreasureItem;
            player.CollectItem(item);
            int stacks = player.GetItemStacks(item.Key);
            pickupToast = stacks > 1 ? $"{item.DisplayName} (x{stacks})!" : $"Got {item.DisplayName}!";
            pickupToastTimer = 2.0f;
            currentRoom.TreasureItem = null;
        }
    }

    // 8. Boss Room Exit Portal -> Next Infinite Floor
    if (currentRoom.Type == RoomType.Boss && currentRoom.IsCleared)
    {
        if (Vector2.Distance(player.Position, roomCenter) <= player.Radius + 24f)
        {
            currentFloor++;
            dungeon = generator.GenerateFloor(currentFloor);
            currentRoom = dungeon.StartRoom!;
            visitedRooms = new HashSet<Room> { currentRoom };
            player.Position = roomCenter;
            pickupToast = $"Floor {currentFloor} (Cycles: {dungeon.CycleCount})";
            pickupToastTimer = 2.0f;
            continue;
        }
    }

    // 9. Door Collisions & Graph Traversal (when room is cleared)
    if (currentRoom.IsCleared)
    {
        foreach (var neighbor in dungeon.GetNeighbors(currentRoom))
        {
            int dx = neighbor.GridX - currentRoom.GridX;
            int dy = neighbor.GridY - currentRoom.GridY;
            Rectangle doorRect = GetDoorRect(dx, dy);

            if (Raylib.CheckCollisionCircleRec(player.Position, player.Radius + 4f, doorRect))
            {
                currentRoom.Projectiles.Clear();
                currentRoom = neighbor;
                visitedRooms.Add(currentRoom);

                // Spawn player inside the opposite doorway of the entered room
                player.Position = (dx, dy) switch
                {
                    (0, -1) => new Vector2(screenWidth / 2f, screenHeight - wallMargin - player.Radius - 20f),
                    (0, 1)  => new Vector2(screenWidth / 2f, wallMargin + player.Radius + 20f),
                    (-1, 0) => new Vector2(screenWidth - wallMargin - player.Radius - 20f, screenHeight / 2f),
                    (1, 0)  => new Vector2(wallMargin + player.Radius + 20f, screenHeight / 2f),
                    _ => roomCenter
                };
                break;
            }
        }
    }

    // 10. Render Geometric Shapes
    Raylib.BeginDrawing();
    Raylib.ClearBackground(new Color(28, 28, 34, 255));

    // Room floor & walls
    Raylib.DrawRectangle(wallMargin, wallMargin, screenWidth - wallMargin * 2, screenHeight - wallMargin * 2, new Color(45, 45, 54, 255));
    Raylib.DrawRectangleLines(wallMargin, wallMargin, screenWidth - wallMargin * 2, screenHeight - wallMargin * 2, Color.LightGray);

    // Doors (Edges in the Undirected Cyclic Graph)
    foreach (var neighbor in dungeon.GetNeighbors(currentRoom))
    {
        int dx = neighbor.GridX - currentRoom.GridX;
        int dy = neighbor.GridY - currentRoom.GridY;
        Rectangle doorRect = GetDoorRect(dx, dy);

        Color doorColor = !currentRoom.IsCleared
            ? Color.Maroon
            : neighbor.Type switch
            {
                RoomType.Boss => Color.Purple,
                RoomType.Treasure => Color.Gold,
                _ => Color.Lime
            };

        Raylib.DrawRectangleRec(doorRect, doorColor);
        Raylib.DrawRectangleLinesEx(doorRect, 2f, Color.White);
    }

    // Treasure Room Item Pedestal
    if (currentRoom.Type == RoomType.Treasure && currentRoom.TreasureItem is not null)
    {
        Raylib.DrawRectangle((int)roomCenter.X - 18, (int)roomCenter.Y - 18, 36, 36, Color.DarkBrown);
        Raylib.DrawCircleV(roomCenter, 12f, Color.Gold);
        string label = currentRoom.TreasureItem.DisplayName;
        int textW = Raylib.MeasureText(label, 18);
        Raylib.DrawText(label, (int)roomCenter.X - textW / 2, (int)roomCenter.Y - 42, 18, Color.Gold);
    }

    // Cleared Boss Room Next-Floor Portal
    if (currentRoom.Type == RoomType.Boss && currentRoom.IsCleared)
    {
        Raylib.DrawCircleV(roomCenter, 26f, Color.DarkPurple);
        Raylib.DrawCircleLines((int)roomCenter.X, (int)roomCenter.Y, 26f, Color.Magenta);
        Raylib.DrawText($"NEXT FLOOR ({currentFloor + 1})", (int)roomCenter.X - 65, (int)roomCenter.Y - 46, 16, Color.Magenta);
    }

    // Stat Orbs
    foreach (var orb in currentRoom.Orbs)
    {
        Raylib.DrawCircleV(orb.Position, orb.Radius, orb.GetColor());
        Raylib.DrawCircleLines((int)orb.Position.X, (int)orb.Position.Y, orb.Radius + 2f, Color.White);
    }

    // Yoshi Tongue Visual
    if (tongueTimer > 0f)
    {
        foreach (var target in tongueTargets)
            Raylib.DrawLineEx(player.Position, target, 5f, Color.Lime);
    }

    // Enemies & Bosses
    foreach (var enemy in currentRoom.Enemies)
    {
        Raylib.DrawCircleV(enemy.Position, enemy.Radius, enemy.IsBoss ? Color.Purple : Color.Red);
        if (enemy.IsBoss)
        {
            Raylib.DrawCircleLines((int)enemy.Position.X, (int)enemy.Position.Y, enemy.Radius + 3f, Color.Magenta);
            Raylib.DrawText($"BOSS: {enemy.Health:0}", (int)enemy.Position.X - 42, (int)enemy.Position.Y - (int)enemy.Radius - 20, 16, Color.Magenta);
        }
    }

    // Projectiles
    foreach (var proj in currentRoom.Projectiles)
        Raylib.DrawCircleV(proj.Position, proj.Radius, Color.Gold);

    // Player (flashes during invulnerability frames)
    bool showPlayer = invulnTimer <= 0f || ((int)(invulnTimer * 16) % 2 == 0);
    if (showPlayer)
        Raylib.DrawCircleV(player.Position, player.Radius, Color.SkyBlue);

    // Floating Pickup Toast
    if (pickupToastTimer > 0f)
    {
        int toastW = Raylib.MeasureText(pickupToast, 18);
        Raylib.DrawText(pickupToast, (int)player.Position.X - toastW / 2, (int)player.Position.Y - 38, 18, Color.White);
    }

    // Top HUD
    Raylib.DrawText($"Floor {currentFloor} | {currentRoom} | Cycles: {dungeon.CycleCount}", 45, 12, 18, Color.RayWhite);
    if (player.HasItem(Player.YoshiKey))
    {
        string eatInfo = player.YoshiMaxTargets > 1 ? $" (x{player.YoshiMaxTargets})" : "";
        string yoshiText = player.CanUseYoshi
            ? $"READY [SPACE]{eatInfo}"
            : $"{player.YoshiCharge}/{player.YoshiMaxCharge} KILLS{eatInfo}";
        Raylib.DrawText($"Yoshi: {yoshiText}", 540, 12, 18, player.CanUseYoshi ? Color.Lime : Color.LightGray);
    }

    // Bottom HUD (Live Orb & Item Stats)
    Raylib.DrawText(
        $"HP: {player.Health}/{player.MaxHealth} | Spd: {player.GetMoveSpeed():0} | Rate: {1f / player.GetFireCooldown():0.0}/s | Dmg: {player.GetProjectileDamage():0} | ShotSpd: {player.GetProjectileSpeed():0} | Luck: {player.GetDropChance() * 100:0}%",
        45, screenHeight - 26, 15, Color.LightGray
    );

    // Top-Right Graph Minimap (Shows Discovered Rooms & Cycle Edges)
    Vector2 mapOrigin = new(screenWidth - 115, 105);
    const float cellStep = 22f;
    const int nodeSize = 14;

    foreach (var room in visitedRooms)
    {
        Vector2 aPos = mapOrigin + new Vector2(room.GridX * cellStep, room.GridY * cellStep);
        foreach (var neighbor in dungeon.GetNeighbors(room))
        {
            Vector2 bPos = mapOrigin + new Vector2(neighbor.GridX * cellStep, neighbor.GridY * cellStep);
            Raylib.DrawLineEx(aPos, bPos, 2f, Color.Gray);
        }
    }

    var visibleNodes = visitedRooms
        .Concat(visitedRooms.SelectMany(r => dungeon.GetNeighbors(r)))
        .Distinct();

    foreach (var room in visibleNodes)
    {
        Vector2 pos = mapOrigin + new Vector2(room.GridX * cellStep, room.GridY * cellStep);
        bool isVisited = visitedRooms.Contains(room);
        Color nodeColor = room.Type switch
        {
            RoomType.Start => Color.SkyBlue,
            RoomType.Treasure => Color.Gold,
            RoomType.Boss => Color.Purple,
            _ => isVisited ? Color.LightGray : Color.DarkGray
        };

        Raylib.DrawRectangle((int)pos.X - nodeSize / 2, (int)pos.Y - nodeSize / 2, nodeSize, nodeSize, nodeColor);
        if (room == currentRoom)
            Raylib.DrawRectangleLines((int)pos.X - nodeSize / 2 - 2, (int)pos.Y - nodeSize / 2 - 2, nodeSize + 4, nodeSize + 4, Color.White);
    }

    Raylib.EndDrawing();
}

Raylib.CloseWindow();