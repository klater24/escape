using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using escape.Blocks;
using escape.Enemies;
using escape.Interfaces;
using escape.Sprites;
using escape.Items;
using escape.Collisions;
using escape.Sounds;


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
    private readonly Texture2D _blockAtlas;
    private readonly ContentManager _content;
    private readonly List<Block> _blocks = new();
    private readonly List<Block> _puzzleBlocks = new();
    private readonly BlockPuzzle? _puzzle;
    private bool _hasPuzzleClue;
    private IItem? _puzzleClue;
    private readonly List<IEnemy> _enemies = new();
    private readonly EnemyManager _enemyManager;
    private readonly Texture2D _itemAtlas;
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
    private readonly Action<int> _addRupees;
    public string Id { get; }
    private readonly HashSet<string> _collectedItems;
    private readonly Dictionary<IItem, string> _itemKeys = new();
    private readonly Texture2D _doorsAtlas;
  

    public Room(
        RoomData data,
        Texture2D blockAtlas,
        ContentManager content,
        Texture2D itemAtlas,
        Texture2D exteriorTexture,
        Texture2D doorsAtlas,
        Player player,
        IInventory inventory,
        Action<int> addRupees,
        string roomId,
        HashSet<string> collectedItems,
        Audio audio,
        HashSet<string> solvedPuzzleDoors)
    {
        Name = data.Name;
        RoomId = roomId;
        MapPosition = new Point(data.MapX, data.MapY);
        _data = data;
        _blockAtlas = blockAtlas;
        _doorsAtlas = doorsAtlas;
        _content = content;
        _itemAtlas = itemAtlas;
        _player = player;
        _inventory = inventory;
        _addRupees = addRupees;
        _audio = audio;
        Id = data.Id;
        _collectedItems = collectedItems;

        _exterior = new RoomExterior(exteriorTexture, Vector2.Zero, 3f);

        CreateExteriorWalls();
        CreateDoors();
        // Side rooms leave empty tiles as air and use solid tiles as platforms
        if (!IsSideScrolling) CreateFloor();
        CreateTileMap();
        if (data.BlockPuzzle is { } puzzleData)
        {
            Door door = _doors.Single(door => door.Id == puzzleData.DoorId && door.IsPuzzleLocked);
            _puzzle = new BlockPuzzle(puzzleData, door, _puzzleBlocks, solvedPuzzleDoors,
                _blockAtlas, _content.Load<SpriteFont>("Fonts/StateFont"), data.TileMap)
            {
                HasClue = _hasPuzzleClue
            };
        }

        _enemyManager = new EnemyManager(_enemies);
        _itemManager = new ItemManager(_items);
        var enemyObstacles = _blocks.Where(block => block.IsSolid).Cast<ISolidCollider>()
            .Concat(_exteriorWalls)
            .Concat(_doors
                .Select(door => (ISolidCollider)new RoomWallCollider(door.Bounds)))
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
            {
                continue;
            }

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
                    _addRupees(1);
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
private void CreateBlock(string type, Vector2 position,float scale, bool isMovable = false)
{
    bool isSolid = type is "water" or "brick" or "metal" or "wood";

    _blocks.Add(new Block(
        _blockAtlas,
        type,
        position,
        scale,
        isSolid,
        isMovable));
}


private void CreateTileItem(string type, Vector2 position)
{
    if (IsCollectedItem(type, position))
        return;

    IItem item = type switch
    {
        "Triforce" => new Triforce(
            new AnimatedSprite(_itemAtlas, new[] { new Rectangle(272, 0, 16, 16), new Rectangle(272, 16, 16, 16) }, position, 0.25f, 2f),
            position),
        "Book" or "PuzzleClue" => new Book(
            ItemSprites.CreateBook(_itemAtlas, position, 2f),
            position),

        "Key" => new Key(
            ItemSprites.CreateKey(_itemAtlas, position, 2f),
            position),

        "Watch" => new Watch(
            ItemSprites.CreateWatch(_itemAtlas, position, 2f),
            position),

        "Heart" => new Heart(
            ItemSprites.CreateHeart(_itemAtlas, position, 2f),
            position),

        "Potion" => new Potion(
            ItemSprites.CreatePotion(_itemAtlas, position, 2f),
            position),

        "HeartContainer" => new HeartContainer(
            ItemSprites.CreateHeartContainer(_itemAtlas, position, 2f),
            position),

        "Rupee" => new Rupee(
            ItemSprites.CreateRupee(_itemAtlas, position, 2f),
            position),

        "Bomb" => new InventoryPickup(
            ItemSprites.CreateBomb(_itemAtlas, position, 2f),
            position,
            ItemType.Bomb),

        "Arrow" => new InventoryPickup(
            ItemSprites.CreateArrow(_itemAtlas, position, 2f),
            position,
            ItemType.Arrow),

        "Bow" => new InventoryPickup(
            ItemSprites.CreateBow(_itemAtlas, position, 2f),
            position,
            ItemType.Bow),

        "Boomerang" => new InventoryPickup(
            ItemSprites.CreateBoomerang(_itemAtlas, position, 2f),
            position,
            ItemType.Boomerang),

        "Map" => new InventoryPickup(
            ItemSprites.CreateMap(_itemAtlas, position, 2f),
            position,
            ItemType.Map),

        "Compass" => new InventoryPickup(
            ItemSprites.CreateCompass(_itemAtlas, position, 2f),
            position,
            ItemType.Compass),

        _ => throw new ArgumentException(
            $"Unknown item type: {type}")
    };

    if (type == "PuzzleClue")
        _puzzleClue = item;

    _items.Add(item);
    _itemKeys.Add(item, GetCollectedItemKey(type, position));
}

private void CreateTileEnemy(string type, Vector2 position)
{
    string animation = type == "Boss" ? "SorcererAttack" : type;

    ISprite sprite = SpriteFactory.CreateEnemySprite(
        _content, animation, position);

    IEnemy enemy = type switch
    {
        "Run" => new EnemyA(sprite, position),
        "DemonFlying" => new EnemyB(sprite, position),
        "ManaSeed" => new EnemyC(sprite, position),
        "Boss" => new Boss(sprite, position),
        _ => throw new ArgumentException($"Unknown enemy type: {type}")
    };

    _enemies.Add(enemy);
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

    // Top wall.
    _exteriorWalls.Add(new RoomWallCollider(
        new Rectangle(0, topWall - wallThickness,
            doorGapStart, wallThickness)));

    _exteriorWalls.Add(new RoomWallCollider(
        new Rectangle(doorGapStart + doorGapSize,
            topWall - wallThickness,
            768 - (doorGapStart + doorGapSize), wallThickness)));

    if (!HasDoor("Top"))
    {
        _exteriorWalls.Add(new RoomWallCollider(
            new Rectangle(doorGapStart, topWall - wallThickness,
                doorGapSize, wallThickness)));
    }

    // Bottom wall.
    _exteriorWalls.Add(new RoomWallCollider(
        new Rectangle(0, bottomWall,
            doorGapStart, wallThickness)));

    _exteriorWalls.Add(new RoomWallCollider(
        new Rectangle(doorGapStart + doorGapSize, bottomWall,
            768 - (doorGapStart + doorGapSize), wallThickness)));

    if (!HasDoor("Bottom"))
    {
        _exteriorWalls.Add(new RoomWallCollider(
            new Rectangle(doorGapStart, bottomWall,
                doorGapSize, wallThickness)));
    }

    // Left wall.
    _exteriorWalls.Add(new RoomWallCollider(
        new Rectangle(leftWall - wallThickness, 0,
            wallThickness, sideGapStart)));

    _exteriorWalls.Add(new RoomWallCollider(
        new Rectangle(leftWall - wallThickness,
            sideGapStart + sideGapSize,
            wallThickness, 528 - (sideGapStart + sideGapSize))));

    if (!HasDoor("Left"))
    {
        _exteriorWalls.Add(new RoomWallCollider(
            new Rectangle(leftWall - wallThickness, sideGapStart,
                wallThickness, sideGapSize)));
    }

    // Right wall.
    _exteriorWalls.Add(new RoomWallCollider(
        new Rectangle(rightWall, 0,
            wallThickness, sideGapStart)));

    _exteriorWalls.Add(new RoomWallCollider(
        new Rectangle(rightWall, sideGapStart + sideGapSize,
            wallThickness, 528 - (sideGapStart + sideGapSize))));

    if (!HasDoor("Right"))
    {
        _exteriorWalls.Add(new RoomWallCollider(
            new Rectangle(rightWall, sideGapStart,
                wallThickness, sideGapSize)));
    }
}

private void CreateFloor()
{
    const int columns = 12;
    const int rows = 7;
    const float tileSize = 48f;
    const float tileScale = 1.5f;

    const float startX = 96f;
    const float startY = 96f;

    for (int row = 0; row < rows; row++)
    {
        for (int column = 0; column < columns; column++)
        {
            Vector2 position = new(
                startX + column * tileSize,
                startY + row * tileSize);

            _floorTiles.Add(new Block(
                _blockAtlas,
                "stone",
                position,
                tileScale,
                false));
        }
    }
}

private void CreateTileMap()
{
    const float tileSize = 48f;
    const float tileScale = 1.5f;
    const float startX = 96f;
    const float startY = 96f;

    for (int row = 0; row < _data.TileMap.Count; row++)
    {
        string[] tiles = _data.TileMap[row]
            .Split(')', StringSplitOptions.RemoveEmptyEntries);

        for (int column = 0; column < tiles.Length; column++)
        {
            string tile = tiles[column].Trim('(');

            Vector2 position = new(
                startX + column * tileSize,
                startY + row * tileSize);

            switch (tile)
            {
                case "0":
                    break;

                case "B":
                    CreateBlock("brick", position, tileScale);
                    break;
                case "J":
                     CreateBlock("wood", position, tileScale, true);
                     _puzzleBlocks.Add(_blocks[^1]);
                    break;

                case "S":
                    CreateBlock("wood", position, tileScale, true);
                    break;

                case "I":
                    _hasPuzzleClue = IsCollectedItem("PuzzleClue", position);
                    CreateTileItem("PuzzleClue", position);
                    break;

                
                case "N":
                    CreateBlock("metal", position, tileScale);
                    break;

                case "V":
                    CreateBlock("water", position, tileScale);
                    break;
                //enemies
                case "E":
                    CreateTileEnemy("Run", position);
                    break;

                case "F":
                    CreateTileEnemy("DemonFlying", position);
                    break;

                case "M":
                    CreateTileEnemy("ManaSeed", position);
                    break;

                case "X":
                    CreateTileEnemy("Boss", position);
                    break;

                //items
                case "T":
                    CreateTileItem("Triforce", position);
                    break;

                case "K":
                    CreateTileItem("Key", position);
                    break;

                case "D":
                    CreateTileItem("Book", position);
                    break;

                case "W":
                    CreateTileItem("Watch", position);
                    break;

                case "H":
                    CreateTileItem("Heart", position);
                    break;

                case "P":
                    CreateTileItem("Potion", position);
                    break;

                case "C":
                    CreateTileItem("HeartContainer", position);
                    break;

                case "R":
                    CreateTileItem("Rupee", position);
                    break;

                case "A":
                    CreateTileItem("Bomb", position);
                    break;

                case "L":
                    CreateTileItem("Arrow", position);
                    break;

                case "O":
                    CreateTileItem("Bow", position);
                    break;

                case "G":
                    CreateTileItem("Boomerang", position);
                    break;
                
                case "Q":
                    CreateTileItem("Map", position);
                    break;

                case "U":
                    CreateTileItem("Compass", position);
                    break;

                default:
                    throw new ArgumentException(
                        $"Unknown tile '{tile}' at row {row}, column {column}.");
            }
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
        if (door.Direction.Equals(
            direction, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
    }

    return false;
}

private DoorAppearance GetDoorAppearance(string direction)
{
    Door? door = _doors.FirstOrDefault(door =>
        door.Direction.Equals(
            direction,
            StringComparison.OrdinalIgnoreCase));

    if (door == null)
        return DoorAppearance.Wall;

    if (door.WasBombed)
        return DoorAppearance.BlownOpen;

    return door.Type switch
    {
        DoorType.Open => DoorAppearance.Door,
        DoorType.Locked => DoorAppearance.Locked,
        DoorType.Bombable => DoorAppearance.Wall,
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

    if (movement.X != 0 && movement.Y != 0)
        return;

    // Predict where the player is trying to move.
    Rectangle attempted = _player.Bounds;

    attempted.Offset(
        (int)Math.Ceiling(Math.Abs(movement.X))
            * Math.Sign(movement.X),
        (int)Math.Ceiling(Math.Abs(movement.Y))
            * Math.Sign(movement.Y));

    // Find a movable block in the player's path.
    Block? block = _blocks.Find(block =>
        block.IsMovable &&
        block.IsActive &&
        block.Bounds.Intersects(attempted));

    if (block == null)
        return;

    // Calculate the destination one tile away.
    Rectangle destination = block.Bounds;

    Point offset = new(
        Math.Sign(movement.X) * BlockPuzzle.TileSize,
        Math.Sign(movement.Y) * BlockPuzzle.TileSize);

    destination.Offset(offset);

    // Check room boundaries.
    if (!BlockPuzzle.Interior.Contains(destination))
        return;

    // Check other solid blocks.
    if (_blocks.Any(other =>
        other != block &&
        other.IsActive &&
        other.IsSolid &&
        other.Bounds.Intersects(destination)))
        return;

    // Check enemies.
    if (_enemies.OfType<ICollidable>().Any(enemy =>
        enemy.IsCollisionEnabled &&
        enemy.Bounds.Intersects(destination)))
        return;

    // Check items.
    if (_items.Any(item =>
        item.Bounds.Intersects(destination)))
        return;

    // Move the block.
    block.Position += offset.ToVector2();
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
    }

    public void Reset()
    {
        foreach (Block block in _blocks)
            block.Reset();

        _enemyManager.Reset();
        _itemManager.Reset();
    }
}
