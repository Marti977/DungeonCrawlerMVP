using System.Numerics;
using DungeonCrawlerMVP.Entities;
using DungeonCrawlerMVP.Generation;
using DungeonCrawlerMVP.Graph;
using DungeonCrawlerMVP.UI;
using Raylib_cs;

const int screenWidth = 960;
const int screenHeight = 640;
const int wallMargin = 40;

Raylib.InitWindow(screenWidth, screenHeight, "Procedural Dungeon Crawler MVP");
Raylib.SetTargetFPS(60);

var generator = new FloorGenerator();
var leaderboard = new LeaderboardManager("leaderboard.txt");
var rng = new Random();
OrbType[] allOrbTypes = Enum.GetValues<OrbType>();

GameState gameState = GameState.StartScreen;
string playerName = "Player 1";
const int maxNameLength = 12;

int currentFloor = 1;
int enemiesKilled = 0;
float runElapsedSeconds = 0f;
int lastRunRank = -1;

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

void StartNewRun()
{
    currentFloor = 1;
    enemiesKilled = 0;
    runElapsedSeconds = 0f;
    lastRunRank = -1;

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
    gameState = GameState.Playing;
}

void DamagePlayer(int amount)
{
    if (invulnTimer > 0f || amount <= 0 || gameState != GameState.Playing) return;

    player.Health = Math.Max(0, player.Health - amount);
    invulnTimer = 0.75f;

    if (player.Health <= 0)
    {
        lastRunRank = leaderboard.RecordAttempt(playerName, currentFloor, enemiesKilled, runElapsedSeconds);
        gameState = GameState.GameOver;
    }
}

Rectangle GetDoorRect(int dx, int dy)
{
    float cx = screenWidth / 2f;
    float cy = screenHeight / 2f;
    const float doorSpan = 74f;
    const float doorDepth = 16f;

    return (dx, dy) switch
    {
        (0, -1) => new Rectangle(cx - doorSpan / 2f, wallMargin - doorDepth / 2f, doorSpan, doorDepth),
        (0, 1)  => new Rectangle(cx - doorSpan / 2f, screenHeight - wallMargin - doorDepth / 2f, doorSpan, doorDepth),
        (-1, 0) => new Rectangle(wallMargin - doorDepth / 2f, cy - doorSpan / 2f, doorDepth, doorSpan),
        (1, 0)  => new Rectangle(screenWidth - wallMargin - doorDepth / 2f, cy - doorSpan / 2f, doorDepth, doorSpan),
        _ => new Rectangle()
    };
}

while (!Raylib.WindowShouldClose())
{
    float dt = Raylib.GetFrameTime();

    // =========================================================
    // STATE 1: START SCREEN & TOP-10 LEADERBOARD
    // =========================================================
    if (gameState == GameState.StartScreen)
    {
        // Handle player name typing
        int charCode = Raylib.GetCharPressed();
        while (charCode > 0)
        {
            if (charCode >= 32 && charCode <= 125 && (char)charCode != '|' && playerName.Length < maxNameLength)
                playerName += (char)charCode;

            charCode = Raylib.GetCharPressed();
        }

        if ((Raylib.IsKeyPressed(KeyboardKey.Backspace) || Raylib.IsKeyPressedRepeat(KeyboardKey.Backspace)) && playerName.Length > 0)
            playerName = playerName[..^1];

        if (Raylib.IsKeyPressed(KeyboardKey.Enter))
            StartNewRun();

        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(22, 22, 28, 255));

        // Title
        const string title = "PROCEDURAL DUNGEON CRAWLER";
        int titleW = Raylib.MeasureText(title, 36);
        Raylib.DrawText(title, screenWidth / 2 - titleW / 2, 34, 36, Color.Gold);

        // Left Column: Name Input, Start Prompt, & Controls
        int leftX = 65;
        Raylib.DrawRectangle(leftX - 15, 105, 365, 455, new Color(34, 34, 44, 255));
        Raylib.DrawRectangleLines(leftX - 15, 105, 365, 455, Color.Gray);

        Raylib.DrawText("PLAYER NAME:", leftX, 125, 20, Color.LightGray);
        Raylib.DrawRectangle(leftX, 155, 330, 42, new Color(18, 18, 24, 255));
        Raylib.DrawRectangleLines(leftX, 155, 330, 42, Color.SkyBlue);

        bool showCursor = ((int)(Raylib.GetTime() * 2) % 2) == 0;
        string displayName = playerName + (showCursor ? "_" : "");
        Raylib.DrawText(displayName, leftX + 12, 165, 22, Color.White);
        Raylib.DrawText("(Type name, Backspace to edit)", leftX, 204, 15, Color.Gray);

        // Start Button Banner
        Raylib.DrawRectangle(leftX, 245, 330, 52, Color.DarkGreen);
        Raylib.DrawRectangleLines(leftX, 245, 330, 52, Color.Lime);
        const string startPrompt = "PRESS [ENTER] TO START";
        int startW = Raylib.MeasureText(startPrompt, 20);
        Raylib.DrawText(startPrompt, leftX + 165 - startW / 2, 261, 20, Color.White);

        // Controls Guide
        Raylib.DrawText("CONTROLS:", leftX, 330, 20, Color.SkyBlue);
        Raylib.DrawText("WASD        - Move", leftX, 362, 18, Color.RayWhite);
        Raylib.DrawText("Arrow Keys  - Shoot", leftX, 390, 18, Color.RayWhite);
        Raylib.DrawText("Spacebar    - Yoshi Eat Ability", leftX, 418, 18, Color.RayWhite);
        Raylib.DrawText("ESC         - Quit Game", leftX, 446, 18, Color.RayWhite);
        Raylib.DrawText("Clear rooms, grab Treasure items,", leftX, 492, 15, Color.LightGray);
        Raylib.DrawText("and defeat Bosses to climb floors.", leftX, 512, 15, Color.LightGray);

        // Right Column: Top 10 Leaderboard
        int boardX = 460;
        int boardW = 445;
        Raylib.DrawRectangle(boardX, 105, boardW, 455, new Color(34, 34, 44, 255));
        Raylib.DrawRectangleLines(boardX, 105, boardW, 455, Color.Gold);

        Raylib.DrawText("TOP 10 LEADERBOARD", boardX + 20, 122, 22, Color.Gold);
        Raylib.DrawLine(boardX + 15, 152, boardX + boardW - 15, 152, Color.Gray);

        // Column Headers
        Raylib.DrawText("#", boardX + 20, 162, 16, Color.LightGray);
        Raylib.DrawText("NAME", boardX + 55, 162, 16, Color.LightGray);
        Raylib.DrawText("FLOOR", boardX + 205, 162, 16, Color.LightGray);
        Raylib.DrawText("KILLS", boardX + 280, 162, 16, Color.LightGray);
        Raylib.DrawText("TIME", boardX + 355, 162, 16, Color.LightGray);

        if (leaderboard.Entries.Count == 0)
        {
            Raylib.DrawText("No attempts recorded yet.", boardX + 95, 310, 18, Color.Gray);
            Raylib.DrawText("Complete a run to claim #1!", boardX + 90, 338, 16, Color.Gray);
        }
        else
        {
            for (int i = 0; i < leaderboard.Entries.Count; i++)
            {
                var entry = leaderboard.Entries[i];
                int rowY = 192 + i * 35;
                Color rowColor = i switch
                {
                    0 => Color.Gold,
                    1 => Color.RayWhite,
                    2 => Color.Orange,
                    _ => Color.LightGray
                };

                Raylib.DrawText($"{i + 1}.", boardX + 20, rowY, 18, rowColor);
                Raylib.DrawText(entry.PlayerName, boardX + 55, rowY, 18, rowColor);
                Raylib.DrawText($"F{entry.FloorReached}", boardX + 212, rowY, 18, rowColor);
                Raylib.DrawText($"{entry.EnemiesKilled}", boardX + 288, rowY, 18, rowColor);
                Raylib.DrawText(entry.FormattedTime, boardX + 355, rowY, 18, rowColor);
            }
        }

        Raylib.EndDrawing();
        continue;
    }

    // =========================================================
    // STATE 2: GAME OVER SCREEN
    // =========================================================
    if (gameState == GameState.GameOver)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.R))
            StartNewRun();
        else if (Raylib.IsKeyPressed(KeyboardKey.M))
            gameState = GameState.StartScreen;

        int totalSeconds = (int)runElapsedSeconds;
        string timeText = $"{totalSeconds / 60:D2}:{totalSeconds % 60:D2}";

        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(18, 18, 22, 255));

        const string overTitle = "YOU DIED";
        Raylib.DrawText(overTitle, screenWidth / 2 - Raylib.MeasureText(overTitle, 46) / 2, 130, 46, Color.Red);

        string statsLine = $"Player: {playerName}  |  Floor: {currentFloor}  |  Kills: {enemiesKilled}  |  Time: {timeText}";
        Raylib.DrawText(statsLine, screenWidth / 2 - Raylib.MeasureText(statsLine, 22) / 2, 210, 22, Color.RayWhite);

        string rankLine = lastRunRank > 0
            ? $"NEW LEADERBOARD RANK: #{lastRunRank}!"
            : "Did not place in the Top 10.";
        Color rankColor = lastRunRank > 0 ? Color.Gold : Color.Gray;
        Raylib.DrawText(rankLine, screenWidth / 2 - Raylib.MeasureText(rankLine, 24) / 2, 265, 24, rankColor);

        const string retryPrompt = "Press [R] to Play Again";
        const string menuPrompt = "Press [M] for Start Screen & Leaderboard";
        Raylib.DrawText(retryPrompt, screenWidth / 2 - Raylib.MeasureText(retryPrompt, 22) / 2, 355, 22, Color.Lime);
        Raylib.DrawText(menuPrompt, screenWidth / 2 - Raylib.MeasureText(menuPrompt, 22) / 2, 395, 22, Color.SkyBlue);

        Raylib.EndDrawing();
        continue;
    }

    // =========================================================
    // STATE 3: ACTIVE GAMEPLAY
    // =========================================================
    runElapsedSeconds += dt;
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
        enemiesKilled += eatenPositions.Count;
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
                player.GetProjectileDamage(),
                isEnemyProjectile: false
            ));
        }

        fireCooldown = player.GetFireCooldown();
    }

    // 4. Update Projectiles & Collisions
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

        if (proj.IsEnemyProjectile)
        {
            if (Vector2.Distance(proj.Position, player.Position) <= proj.Radius + player.Radius)
            {
                DamagePlayer((int)MathF.Round(proj.Damage));
                currentRoom.Projectiles.RemoveAt(i);
            }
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
                    enemiesKilled++;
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

    // 5. Update Enemy AI, Ranged Attacks, Boss Summons, & Contact Damage
    List<Enemy> pendingSummons = new();

    for (int i = 0; i < currentRoom.Enemies.Count; i++)
    {
        var enemy = currentRoom.Enemies[i];
        Vector2 toPlayer = player.Position - enemy.Position;
        Vector2 aimDir = toPlayer != Vector2.Zero ? Vector2.Normalize(toPlayer) : Vector2.UnitY;

        if (toPlayer != Vector2.Zero)
            enemy.Position += aimDir * enemy.Speed * dt;

        enemy.Position = new Vector2(
            Math.Clamp(enemy.Position.X, wallMargin + enemy.Radius, screenWidth - wallMargin - enemy.Radius),
            Math.Clamp(enemy.Position.Y, wallMargin + enemy.Radius, screenHeight - wallMargin - enemy.Radius)
        );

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

        enemy.FireTimer -= dt;
        if (enemy.FireTimer <= 0f)
        {
            enemy.FireTimer = enemy.FireInterval;

            if (enemy.IsBoss)
            {
                for (int s = -1; s <= 1; s++)
                {
                    float angle = s * 0.22f;
                    float cos = MathF.Cos(angle);
                    float sin = MathF.Sin(angle);
                    Vector2 spreadDir = new(aimDir.X * cos - aimDir.Y * sin, aimDir.X * sin + aimDir.Y * cos);

                    currentRoom.Projectiles.Add(new Projectile(
                        enemy.Position,
                        spreadDir * 340f,
                        radius: 8f,
                        damage: enemy.Damage * 0.75f,
                        isEnemyProjectile: true
                    ));
                }
            }
            else
            {
                currentRoom.Projectiles.Add(new Projectile(
                    enemy.Position,
                    aimDir * 260f,
                    radius: 6f,
                    damage: enemy.Damage * 0.8f,
                    isEnemyProjectile: true
                ));
            }
        }

        if (enemy.IsBoss)
        {
            enemy.SummonTimer -= dt;
            if (enemy.SummonTimer <= 0f)
            {
                enemy.SummonTimer = enemy.SummonInterval;

                for (int k = 0; k < 3; k++)
                {
                    float angle = k * (MathF.Tau / 3f) + (float)rng.NextDouble() * 0.5f;
                    Vector2 offset = new(MathF.Cos(angle) * 65f, MathF.Sin(angle) * 65f);
                    Vector2 spawnPos = new(
                        Math.Clamp(enemy.Position.X + offset.X, wallMargin + 25f, screenWidth - wallMargin - 25f),
                        Math.Clamp(enemy.Position.Y + offset.Y, wallMargin + 25f, screenHeight - wallMargin - 25f)
                    );
                    pendingSummons.Add(generator.CreateNormalEnemy(spawnPos, currentFloor));
                }
            }
        }

        if (Vector2.Distance(player.Position, enemy.Position) <= player.Radius + enemy.Radius)
        {
            DamagePlayer((int)MathF.Round(enemy.Damage));
        }
    }

    if (pendingSummons.Count > 0)
        currentRoom.Enemies.AddRange(pendingSummons);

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

    // 9. Door Collisions & Graph Traversal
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

    // 10. Render Gameplay
    Raylib.BeginDrawing();
    Raylib.ClearBackground(new Color(28, 28, 34, 255));

    Raylib.DrawRectangle(wallMargin, wallMargin, screenWidth - wallMargin * 2, screenHeight - wallMargin * 2, new Color(45, 45, 54, 255));
    Raylib.DrawRectangleLines(wallMargin, wallMargin, screenWidth - wallMargin * 2, screenHeight - wallMargin * 2, Color.LightGray);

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

    if (currentRoom.Type == RoomType.Treasure && currentRoom.TreasureItem is not null)
    {
        Raylib.DrawRectangle((int)roomCenter.X - 18, (int)roomCenter.Y - 18, 36, 36, Color.DarkBrown);
        Raylib.DrawCircleV(roomCenter, 12f, Color.Gold);
        string label = currentRoom.TreasureItem.DisplayName;
        int textW = Raylib.MeasureText(label, 18);
        Raylib.DrawText(label, (int)roomCenter.X - textW / 2, (int)roomCenter.Y - 42, 18, Color.Gold);
    }

    if (currentRoom.Type == RoomType.Boss && currentRoom.IsCleared)
    {
        Raylib.DrawCircleV(roomCenter, 26f, Color.DarkPurple);
        Raylib.DrawCircleLines((int)roomCenter.X, (int)roomCenter.Y, 26f, Color.Magenta);
        Raylib.DrawText($"NEXT FLOOR ({currentFloor + 1})", (int)roomCenter.X - 65, (int)roomCenter.Y - 46, 16, Color.Magenta);
    }

    foreach (var orb in currentRoom.Orbs)
    {
        Raylib.DrawCircleV(orb.Position, orb.Radius, orb.GetColor());
        Raylib.DrawCircleLines((int)orb.Position.X, (int)orb.Position.Y, orb.Radius + 2f, Color.White);
    }

    if (tongueTimer > 0f)
    {
        foreach (var target in tongueTargets)
            Raylib.DrawLineEx(player.Position, target, 5f, Color.Lime);
    }

    foreach (var enemy in currentRoom.Enemies)
    {
        Raylib.DrawCircleV(enemy.Position, enemy.Radius, enemy.IsBoss ? Color.Purple : Color.Red);
        if (enemy.IsBoss)
        {
            Raylib.DrawCircleLines((int)enemy.Position.X, (int)enemy.Position.Y, enemy.Radius + 3f, Color.Magenta);
            Raylib.DrawText($"BOSS: {enemy.Health:0}", (int)enemy.Position.X - 42, (int)enemy.Position.Y - (int)enemy.Radius - 20, 16, Color.Magenta);
        }
    }

    foreach (var proj in currentRoom.Projectiles)
    {
        if (proj.IsEnemyProjectile)
        {
            Raylib.DrawCircleV(proj.Position, proj.Radius, Color.Red);
            Raylib.DrawCircleV(proj.Position, proj.Radius * 0.45f, Color.Orange);
        }
        else
        {
            Raylib.DrawCircleV(proj.Position, proj.Radius, Color.Gold);
        }
    }

    bool showPlayer = invulnTimer <= 0f || ((int)(invulnTimer * 16) % 2 == 0);
    if (showPlayer)
        Raylib.DrawCircleV(player.Position, player.Radius, Color.SkyBlue);

    if (pickupToastTimer > 0f)
    {
        int toastW = Raylib.MeasureText(pickupToast, 18);
        Raylib.DrawText(pickupToast, (int)player.Position.X - toastW / 2, (int)player.Position.Y - 38, 18, Color.White);
    }

    // Top HUD
    Raylib.DrawText($"Floor {currentFloor} | {currentRoom} | Kills: {enemiesKilled}", 45, 12, 18, Color.RayWhite);
    if (player.HasItem(Player.YoshiKey))
    {
        string eatInfo = player.YoshiMaxTargets > 1 ? $" (x{player.YoshiMaxTargets})" : "";
        string yoshiText = player.CanUseYoshi
            ? $"READY [SPACE]{eatInfo}"
            : $"{player.YoshiCharge}/{player.YoshiMaxCharge} KILLS{eatInfo}";
        Raylib.DrawText($"Yoshi: {yoshiText}", 560, 12, 18, player.CanUseYoshi ? Color.Lime : Color.LightGray);
    }

    // Bottom HUD
    Raylib.DrawText(
        $"HP: {player.Health}/{player.MaxHealth} | Spd: {player.GetMoveSpeed():0} | Rate: {1f / player.GetFireCooldown():0.0}/s | Dmg: {player.GetProjectileDamage():0} | ShotSpd: {player.GetProjectileSpeed():0} | Luck: {player.GetDropChance() * 100:0}%",
        45, screenHeight - 26, 15, Color.LightGray
    );

    // Top-Right Graph Minimap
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