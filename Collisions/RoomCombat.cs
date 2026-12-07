using escape.Enemies;
using escape.Interfaces;
using escape.Levels;
using escape.Projectiles;
using Microsoft.Xna.Framework;

namespace escape.Collisions;

internal sealed class RoomCombat
{
    private readonly Player _player;
    private readonly ProjectileManager _projectiles;
    private readonly LevelManager _levels;
    private readonly List<Boss> _roomBosses = new();

    public RoomCombat(Player player, ProjectileManager projectiles, LevelManager levels)
    {
        _player = player;
        _projectiles = projectiles;
        _levels = levels;
    }

    public void ConnectRoom()
    {
        DisconnectRoom();
        _projectiles.Reset();
        RefreshObstacles();

        foreach (var boss in _levels.CurrentRoom.Enemies.OfType<Boss>())
        {
            boss.FireRequested += SpawnBossProjectile;
            _roomBosses.Add(boss);
        }
    }

    public void DisconnectRoom()
    {
        foreach (var boss in _roomBosses)
            boss.FireRequested -= SpawnBossProjectile;

        _roomBosses.Clear();
    }

    public void Update(GameTime gameTime)
    {
        RefreshObstacles();
        _projectiles.Update(gameTime);

        foreach (var enemy in _levels.CurrentRoom.Enemies.OfType<IDamageable>())
            CombatCollisionHandler.Resolve(_player, enemy);

        _projectiles.ResolveCombat(_player, _levels.CurrentRoom.Enemies.OfType<IDamageable>());
    }

    private void RefreshObstacles()
    {
        var room = _levels.CurrentRoom;
        _projectiles.Obstacles = room.Blocks.Cast<ISolidCollider>()
            .Concat(room.ExteriorWalls)
            .Concat(room.BombableWalls)
            .ToArray();
    }

    private void SpawnBossProjectile(Vector2 position)
    {
        if (_player.IsDefeated) return;

        Vector2 direction = _player.Bounds.Center.ToVector2() - (position + new Vector2(8, 16));
        if (direction.LengthSquared() < 0.001f)
            direction = Vector2.UnitX;

        _projectiles.SpawnBossProjectile(position, direction);
    }
}
