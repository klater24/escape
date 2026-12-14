using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using escape.Blocks;
using escape.Enemies;
using escape.Interfaces;
using escape.Items;
using escape.Collisions;
using escape.Sounds;
using escape.Economy;

namespace escape.Levels;

public class Room
{
   private readonly Audio _audio;
    public string Name { get; }
    public Point MapPosition { get; }
    public string RoomId { get; }
    public bool IsSideScrolling => _data.RoomType.Equals("SideScrolling", StringComparison.OrdinalIgnoreCase);

    private readonly RoomExterior _exterior;
    private readonly RoomData _data;
    private readonly List<Block> _blocks = new();
    private readonly List<Block> _puzzleBlocks = new();
    private readonly BlockPuzzle? _puzzle;
    private bool _hasPuzzleClue;
    private IItem? _puzzleClue;
    private readonly List<IEnemy> _enemies = new();
    private readonly EnemyManager _enemyManager;
    private readonly List<IItem> _items = new();
    private readonly ItemManager _itemManager;

    public IReadOnlyList<IItem> Items => _items;
    public IReadOnlyList<Block> Blocks => _blocks;
    public IReadOnlyList<IEnemy> Enemies => _enemies;

    private readonly List<RoomWallCollider> _exteriorWalls = new();
    public IReadOnlyList<RoomWallCollider> ExteriorWalls => _exteriorWalls;
    private readonly List<Door> _doors = new();
    public IReadOnlyList<Door> Doors => _doors;
    private readonly List<Block> _floorTiles = new();
    private readonly IInventory _inventory;
    private readonly Player _player;
    private readonly RupeeWallet _wallet;
    public string Id { get; }
    private readonly HashSet<string> _collectedItems;
    private readonly Dictionary<IItem, string> _itemKeys = new();
    private readonly Texture2D _doorsAtlas;
    private readonly SpriteFont? _bombHintFont;
    private readonly RoomTileFactory _tileFactory;

    public Room(
        RoomData data,
        Texture2D blockAtlas,
        ContentManager content,
        Texture2D itemAtlas,
        Texture2D exteriorTexture,
        Texture2D doorsAtlas,
        Player player,
        IInventory inventory,
        RupeeWallet wallet,
        string roomId,
        HashSet<string> collectedItems,
        Audio audio,
        HashSet<string> solvedPuzzleDoors)
    {
        Name = data.Name;
        RoomId = roomId;
        MapPosition = new Point(data.MapX, data.MapY);
        _data = data;
        _doorsAtlas = doorsAtlas;
        _player = player;
        _inventory = inventory;
        _wallet = wallet;
        _audio = audio;
        Id = data.Id;
        _collectedItems = collectedItems;
        _tileFactory = new RoomTileFactory(blockAtlas, itemAtlas, content);

        _exterior = new RoomExterior(exteriorTexture, Vector2.Zero, 3f);

        CreateExteriorWalls();
        CreateDoors();
        if (_doors.Any(door => door.IsBombable))
            _bombHintFont = content.Load<SpriteFont>("Fonts/StateFont");

        // Side rooms leave empty tiles as air and use solid tiles as platforms.
        if (!IsSideScrolling)
            _floorTiles.AddRange(_tileFactory.CreateFloor());

        CreateTileMap();

        if (data.BlockPuzzle is { } puzzleData)
        {
            Door door = _doors.Single(door =>
                door.Id == puzzleData.DoorId && door.IsPuzzleLocked);

            _puzzle = new BlockPuzzle(
                puzzleData,
                door,
                _puzzleBlocks,
                solvedPuzzleDoors,
                blockAtlas,
                content.Load<SpriteFont>("Fonts/StateFont"),
                data.TileMap)
            {
                HasClue = _hasPuzzleClue
            };
        }

        _enemyManager = new EnemyManager(_enemies);
        _itemManager = new ItemManager(_items);

        var enemyObstacles = _blocks
            .Where(block => block.IsSolid)
            .Cast<ISolidCollider>()
            .Concat(_exteriorWalls)
            .Concat(_doors.Select(door => (ISolidCollider)new RoomWallCollider(door.Bounds)))
            .ToArray();

        foreach (var enemy in _enemies.OfType<IEnvironmentEnemy>())
            enemy.Obstacles = enemyObstacles;
    }

    private static Vector2 NormalizeItemTilePosition(Vector2 position)
    {
        const float tileSize = 48f;
        float x = (float)Math.Floor(position.X / tileSize) * tileSize;
        float y = (float)Math.Floor(position.Y / tileSize) * tileSize;
        return new Vector2(x, y);
    }

    private string GetCollectedItemKey(string itemType, Vector2 position)
    {
        Vector2 stablePosition = NormalizeItemTilePosition(position);
        int x = (int)Math.Round(stablePosition.X);
        int y = (int)Math.Round(stablePosition.Y);
        return $"{RoomId}:{itemType}:{x}:{y}";
    }

    private bool IsCollectedItem(string itemType, Vector2 position)
    {
        return _collectedItems.Contains(GetCollectedItemKey(itemType, position));
    }

    private void CheckItemCollisions()
    {
        foreach (IItem item in _items.ToList())
        {
            if (!AABBCollisionDetector.IsColliding(_player, item))
                continue;

            switch (item)
            {
                case Triforce:
                    _inventory.AddItem(ItemType.Triforce);
                    break;

                case Key:
                    _inventory.AddItem(ItemType.Key);
                    break;

                case Book when item == _puzzleClue && _puzzle != null:
                    _puzzle.HasClue = true;
                    _audio.PlaySound("ItemPickup");
                    break;

                case Book:
                    _inventory.AddItem(ItemType.Book);
                    break;

                case Watch:
                    _inventory.AddItem(ItemType.Watch);
                    break;

                case Potion:
                    _inventory.AddItem(ItemType.Potion);
                    break;

                case Heart:
                    _player.RestoreHealth();
                    _audio.PlaySound("ItemPickup");
                    break;

                case HeartContainer:
                    _player.IncreaseMaxHealth();
                    _audio.PlaySound("ItemPickup");
                    break;

                case Rupee:
                    _wallet.Add();
                    _audio.PlaySound("ItemPickup");
                    break;

                case InventoryPickup pickup:
                    _inventory.AddItem(pickup.ItemType);
                    break;

                default:
                    continue;
            }

            // Use the spawn identity: pickup animations move across tile boundaries.
            _collectedItems.Add(_itemKeys[item]);
            _itemKeys.Remove(item);
            _items.Remove(item);
        }
    }

    private void CreateTileItem(string type, Vector2 position)
    {
        if (IsCollectedItem(type, position))
            return;

        IItem item = _tileFactory.CreateItem(type, position);

        if (type == "PuzzleClue")
            _puzzleClue = item;

        _items.Add(item);
        _itemKeys.Add(item, GetCollectedItemKey(type, position));
    }

    private void CreateExteriorWalls()
    {
        const int wallThickness = 96;
        const int leftWall = 96;
        const int rightWall = 672;
        const int topWall = 96;
        const int bottomWall = 432;
        const int doorGapStart = 336;
        const int doorGapSize = 96;
        const int sideGapStart = 216;
        const int sideGapSize = 96;

        // Top and bottom walls.
        CreateWallWithDoor(
            new Rectangle(0, topWall - wallThickness, 768, wallThickness),
            doorGapStart, doorGapSize, "Top", true);

        CreateWallWithDoor(
            new Rectangle(0, bottomWall, 768, wallThickness),
            doorGapStart, doorGapSize, "Bottom", true);

        // Left and right walls.
        CreateWallWithDoor(
            new Rectangle(leftWall - wallThickness, 0, wallThickness, 528),
            sideGapStart, sideGapSize, "Left", false);

        CreateWallWithDoor(
            new Rectangle(rightWall, 0, wallThickness, 528),
            sideGapStart, sideGapSize, "Right", false);
    }

    private void CreateWallWithDoor(
        Rectangle wall, int gapStart, int gapSize, string direction, bool horizontal)
    {
        Rectangle beforeGap;
        Rectangle afterGap;
        Rectangle gap;

        if (horizontal)
        {
            // Split the wall along the X-axis.
            beforeGap = new Rectangle(wall.X, wall.Y, gapStart, wall.Height);
            afterGap = new Rectangle(
                wall.X + gapStart + gapSize,
                wall.Y,
                wall.Width - gapStart - gapSize,
                wall.Height);
            gap = new Rectangle(wall.X + gapStart, wall.Y, gapSize, wall.Height);
        }
        else
        {
            // Split the wall along the Y-axis.
            beforeGap = new Rectangle(wall.X, wall.Y, wall.Width, gapStart);
            afterGap = new Rectangle(
                wall.X,
                wall.Y + gapStart + gapSize,
                wall.Width,
                wall.Height - gapStart - gapSize);
            gap = new Rectangle(wall.X, wall.Y + gapStart, wall.Width, gapSize);
        }

        _exteriorWalls.Add(new RoomWallCollider(beforeGap));
        _exteriorWalls.Add(new RoomWallCollider(afterGap));

        if (!HasDoor(direction))
            _exteriorWalls.Add(new RoomWallCollider(gap));
    }

    private void CreateTileMap()
    {
        const float tileSize = 48f;
        const float tileScale = 1.5f;
        const float startX = 96f;
        const float startY = 96f;

        // Maps each tile symbol to the object it creates.
        Dictionary<string, Action<Vector2>> tileCreators = new()
        {
            // Blocks.
            ["B"] = position => _blocks.Add(
                _tileFactory.CreateBlock("brick", position, tileScale)),
            ["J"] = position =>
            {
                Block block = _tileFactory.CreateBlock("wood", position, tileScale);
                _blocks.Add(block);
                _puzzleBlocks.Add(block);
            },
            ["S"] = position => _blocks.Add(
                _tileFactory.CreateBlock("wood", position, tileScale)),
            ["N"] = position => _blocks.Add(
                _tileFactory.CreateBlock("metal", position, tileScale)),
            ["V"] = position => _blocks.Add(
                _tileFactory.CreateBlock("water", position, tileScale)),

            // Enemies.
            ["E"] = position => _enemies.Add(
                _tileFactory.CreateEnemy("Run", position)),
            ["F"] = position => _enemies.Add(
                _tileFactory.CreateEnemy("DemonFlying", position)),
            ["M"] = position => _enemies.Add(
                _tileFactory.CreateEnemy("ManaSeed", position)),
            ["X"] = position => _enemies.Add(
                _tileFactory.CreateEnemy("Boss", position)),

            // Items.
            ["T"] = position => CreateTileItem("Triforce", position),
            ["K"] = position => CreateTileItem("Key", position),
            ["D"] = position => CreateTileItem("Book", position),
            ["I"] = position =>
            {
                _hasPuzzleClue = IsCollectedItem("PuzzleClue", position);
                CreateTileItem("PuzzleClue", position);
            },
            ["W"] = position => CreateTileItem("Watch", position),
            ["H"] = position => CreateTileItem("Heart", position),
            ["P"] = position => CreateTileItem("Potion", position),
            ["C"] = position => CreateTileItem("HeartContainer", position),
            ["R"] = position => CreateTileItem("Rupee", position),
            ["A"] = position => CreateTileItem("Bomb", position),
            ["L"] = position => CreateTileItem("Arrow", position),
            ["O"] = position => CreateTileItem("Bow", position),
            ["G"] = position => CreateTileItem("Boomerang", position),
            ["Q"] = position => CreateTileItem("Map", position),
            ["U"] = position => CreateTileItem("Compass", position)
        };

        for (int row = 0; row < _data.TileMap.Count; row++)
        {
            string[] tiles = _data.TileMap[row]
                .Split(')', StringSplitOptions.RemoveEmptyEntries);

            for (int column = 0; column < tiles.Length; column++)
            {
                string tile = tiles[column].Trim('(');

                // Empty tile.
                if (tile == "0")
                    continue;

                Vector2 position = new(
                    startX + column * tileSize,
                    startY + row * tileSize);

                if (!tileCreators.TryGetValue(tile, out Action<Vector2>? createTile))
                {
                    throw new ArgumentException(
                        $"Unknown tile '{tile}' at row {row}, column {column}.");
                }

                createTile(position);
            }
        }
    }

    private void CreateDoors()
    {
        foreach (DoorData doorData in _data.Doors)
        {
            Rectangle bounds = doorData.Direction.ToLowerInvariant() switch
            {
                "top" => new Rectangle(336, 48, 96, 48),
                "bottom" => new Rectangle(336, 432, 96, 48),
                "left" => new Rectangle(48, 216, 48, 96),
                "right" => new Rectangle(672, 216, 48, 96),
                _ => throw new ArgumentException(
                    $"Unknown door direction: {doorData.Direction}")
            };

            _doors.Add(new Door(
                bounds,
                doorData.DestinationDoor,
                doorData.DestinationRoom,
                doorData.Id,
                doorData.Type,
                doorData.Direction));
        }
    }

    private bool HasDoor(string direction)
    {
        foreach (DoorData door in _data.Doors)
        {
            if (door.Direction.Equals(direction, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private DoorAppearance GetDoorAppearance(string direction)
    {
        Door? door = _doors.FirstOrDefault(door =>
            door.Direction.Equals(direction, StringComparison.OrdinalIgnoreCase));

        if (door == null)
            return DoorAppearance.Wall;

        return door.StateMachine.CurrentState switch
        {
            DoorState.Open => DoorAppearance.Door,
            DoorState.Locked => DoorAppearance.Locked,
            DoorState.PuzzleLocked or DoorState.Bombable => DoorAppearance.Pattern,
            DoorState.Bombed => DoorAppearance.BlownOpen,
            _ => DoorAppearance.Wall
        };
    }

    public IEnumerable<ISolidCollider> BombableWalls => _doors
        .Where(door => door.IsBombable)
        .Select(door => (ISolidCollider)new RoomWallCollider(door.Bounds));

  

    
internal void TryPushBlock(Vector2 movement)
{
    if (movement == Vector2.Zero)
        return;
        Rectangle attempted = _player.Bounds;

        attempted.Offset(
            (int)Math.Ceiling(Math.Abs(movement.X)) * Math.Sign(movement.X),
            (int)Math.Ceiling(Math.Abs(movement.Y)) * Math.Sign(movement.Y));

    Point offset = new Point(
        Math.Sign(movement.X) * BlockPuzzle.TileSize,
        Math.Sign(movement.Y) * BlockPuzzle.TileSize
    );


    Rectangle attemptedPlayerBounds = _player.Bounds;

    attemptedPlayerBounds.Offset(
        Math.Sign(movement.X),
        Math.Sign(movement.Y)
    );

    Block? block = _blocks.FirstOrDefault(block =>block.IsMovable && block.IsActive &&block.Bounds.Intersects(attemptedPlayerBounds));

if (block == null)
    return;

Rectangle destination = block.Bounds;
    destination.Offset(offset);
        if (!BlockPuzzle.Interior.Contains(destination))
            return;

        if (_blocks.Any(other =>
            other != block &&
            other.IsActive &&
            other.IsSolid &&
            other.Bounds.Intersects(destination)))
            return;

        if (_enemies.OfType<ICollidable>().Any(enemy =>
            enemy.IsCollisionEnabled &&
            enemy.Bounds.Intersects(destination)))
            return;

        if (_items.Any(item => item.Bounds.Intersects(destination)))
            return;

    if (_exteriorWalls.Any(wall =>wall.Bounds.Intersects(destination)))
      return;

    if (_doors.Any(door =>!door.CanTraverse(_inventory) &&door.Bounds.Intersects(destination)))
        return;

    if (_blocks.Any(other =>other != block &&other.IsActive &&other.IsSolid &&other.Bounds.Intersects(destination)))
        return;

    if (_enemies.OfType<ICollidable>().Any(enemy =>enemy.IsCollisionEnabled &&enemy.Bounds.Intersects(destination)))
        return;

    if (_items.Any(item =>item.Bounds.Intersects(destination)))
        return;

    if (_player.Bounds.Intersects(destination))
        return;
    block.StartMoving(offset.ToVector2());
}


    public void Update(GameTime gameTime)
    {
        foreach (Block block in _blocks)
            block.Update(gameTime);

        _enemyManager.Update(gameTime);
        _itemManager.Update(gameTime);

        CheckItemCollisions();
        _puzzle?.CheckArrangement();
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        _exterior.Draw(spriteBatch);

        _exterior.DrawOpening(spriteBatch, _doorsAtlas, GetDoorAppearance("Top"), DoorDirection.Up);
        _exterior.DrawOpening(spriteBatch, _doorsAtlas, GetDoorAppearance("Left"), DoorDirection.Left);
        _exterior.DrawOpening(spriteBatch, _doorsAtlas, GetDoorAppearance("Right"), DoorDirection.Right);
        _exterior.DrawOpening(spriteBatch, _doorsAtlas, GetDoorAppearance("Bottom"), DoorDirection.Down);

        foreach (Block tile in _floorTiles)
            tile.Draw(spriteBatch);

        foreach (Block block in _blocks)
            block.Draw(spriteBatch);

        _enemyManager.Draw(spriteBatch);
        _itemManager.Draw(spriteBatch);
        _puzzle?.Draw(spriteBatch);
        DrawBombHint(spriteBatch);
    }

    private void DrawBombHint(SpriteBatch spriteBatch)
    {
        if (_bombHintFont is not { } font)
            return;

        const string hint = "Try a bomb";
        const int hintRange = 72;
        const int padding = 8;
        Vector2 size = font.MeasureString(hint);

        foreach (Door door in _doors)
        {
            if (!door.IsBombable)
                continue;

            Rectangle bounds = door.Bounds;
            Rectangle nearby = bounds;
            nearby.Inflate(hintRange, hintRange);
            if (!nearby.Contains(_player.Bounds.Center))
                continue;

            Vector2 position = door.Direction.ToLowerInvariant() switch
            {
                "top" => new Vector2(bounds.Center.X - size.X / 2, bounds.Bottom + padding),
                "bottom" => new Vector2(bounds.Center.X - size.X / 2, bounds.Top - size.Y - padding),
                "left" => new Vector2(bounds.Right + padding, bounds.Center.Y - size.Y / 2),
                _ => new Vector2(bounds.Left - size.X - padding, bounds.Center.Y - size.Y / 2)
            };
            spriteBatch.DrawString(font, hint, position + Vector2.One, Color.Black);
            spriteBatch.DrawString(font, hint, position, Color.White);
        }
    }

    public void Reset()
    {
        foreach (Block block in _blocks)
            block.Reset();

        _enemyManager.Reset();
        _itemManager.Reset();
    }
}
