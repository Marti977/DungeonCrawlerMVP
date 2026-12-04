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
DungeonGraph dungeon = generator.GenerateFloor();
Room currentRoom = dungeon.StartRoom!;
var player = new Player(new Vector2(screenWidth / 2f, screenHeight / 2f));

float fireCooldown = 0f;
float tongueTimer = 0f;
Vector2 tongueTarget = Vector2.Zero;

while (!Raylib.WindowShouldClose())
{
    float dt = Raylib.GetFrameTime();
    fireCooldown = Math.Max(0f, fireCooldown - dt);
    tongueTimer = Math.Max(0f, tongueTimer - dt);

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
    if (Raylib.IsKeyPressed(KeyboardKey.Space) && player.TryEatEnemy(currentRoom.Enemies, out Vector2 eatenPos))
    {
        tongueTarget = eatenPos;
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
        float spreadStep = 0.18f; // ~10 degrees between spread shots

        for (int i = 0; i < count; i++)
        {
            float angleOffset = (i - (count - 1) / 2f) * spreadStep;
            float cos = MathF.Cos(angleOffset);
            float sin = MathF.Sin(angleOffset);
            Vector2 dir = new(baseDir.X * cos - baseDir.Y * sin, baseDir.X * sin + baseDir.Y * cos);

            currentRoom.Projectiles.Add(new Projectile(
                player.Position,
                dir * 500f,
                player.GetProjectileRadius(),
                player.GetProjectileDamage()
            ));
        }

        fireCooldown = 0.25f;
    }

    // 4. Update Projectiles & Enemy Collisions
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
                    currentRoom.Enemies.RemoveAt(e);
                    player.OnEnemyKilled();
                }
                break;
            }
        }
    }

    if (currentRoom.Enemies.Count == 0)
        currentRoom.IsCleared = true;

    // TODO:
    // - Update enemy movement toward player and handle player damage
    // - Check door collisions when currentRoom.IsCleared is true to transition between neighbor rooms
    // - Check item pedestal pickup in Treasure rooms

    // 5. Render Geometric Shapes
    Raylib.BeginDrawing();
    Raylib.ClearBackground(Color.DarkGray);

    Raylib.DrawRectangleLines(wallMargin, wallMargin, screenWidth - wallMargin * 2, screenHeight - wallMargin * 2, Color.LightGray);

    if (tongueTimer > 0f)
        Raylib.DrawLineEx(player.Position, tongueTarget, 5f, Color.Lime);

    foreach (var enemy in currentRoom.Enemies)
        Raylib.DrawCircleV(enemy.Position, enemy.Radius, enemy.IsBoss ? Color.Purple : Color.Red);

    foreach (var proj in currentRoom.Projectiles)
        Raylib.DrawCircleV(proj.Position, proj.Radius, Color.Gold);

    Raylib.DrawCircleV(player.Position, player.Radius, Color.SkyBlue);

    // HUD
    Raylib.DrawText($"Room: {currentRoom} | HP: {player.Health}", 45, 12, 18, Color.RayWhite);
    if (player.HasItem(Player.YoshiKey))
    {
        string yoshiText = player.CanUseYoshi ? "READY [SPACE]" : $"{player.YoshiCharge}/{player.YoshiMaxCharge} KILLS";
        Raylib.DrawText($"Yoshi: {yoshiText}", 680, 12, 18, player.CanUseYoshi ? Color.Lime : Color.LightGray);
    }

    Raylib.EndDrawing();
}

Raylib.CloseWindow();